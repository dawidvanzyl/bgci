using Jobs.Application.Commands;
using Jobs.Application.LiveTest;
using Jobs.Application.Models;
using Jobs.Testing;
using Jobs.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using System.Text.Json;
using Xunit;

namespace Jobs.Application.Tests.Commands;

public sealed class RunBggLiveTestCommandHandlerTests : IClassFixture<JobsTestFixture>
{
	private const int _bggId = 3179;
	private const long _leftoverItemId = 900;
	private const long _addedItemId = 555;

	private readonly JobsTestContext _context;
	private readonly RunBggLiveTestCommandHandler _handler;
	private readonly Guid _addRequestId = Guid.NewGuid();
	private readonly Guid _leftoverRemoveId = Guid.NewGuid();
	private readonly Guid _addedRemoveId = Guid.NewGuid();
	private readonly Guid _ratingSetId = Guid.NewGuid();
	private readonly Guid _ratingClearId = Guid.NewGuid();
	private readonly Guid _weightSetId = Guid.NewGuid();
	private readonly Guid _weightClearId = Guid.NewGuid();
	private readonly Guid _ageSetId = Guid.NewGuid();
	private readonly Guid _ageClearId = Guid.NewGuid();

	public RunBggLiveTestCommandHandlerTests(JobsTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RunBggLiveTestCommandHandler>();
		_context.Services.LiveWritableGameIs(new LiveTestGame(_bggId, "Action Test", true));
		_context.Services.TestQueueReturns(
			_addRequestId,
			new Dictionary<long, Guid> { [_leftoverItemId] = _leftoverRemoveId, [_addedItemId] = _addedRemoveId });
		_context.Services.TestRatingQueueReturns(_ratingSetId, _ratingClearId);
		_context.Services.TestRatingReads(7.5m, null);
		_context.Services.TestWeightVoteQueueReturns(_weightSetId, _weightClearId);
		_context.Services.TestWeightVoteReads(3, null);
		_context.Services.TestAgeVoteQueueReturns(_ageSetId, _ageClearId);
		_context.Services.TestAgeVoteReads((null, 14), (10, 14), (null, 14), (null, null));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestAgeVote(id: _ageSetId, ageVote: 10));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestAgeVote(id: _ageClearId, ageVote: null));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestWeightVote(id: _weightSetId, weightVote: 3));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestWeightVote(id: _weightClearId, weightVote: null));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestRating(id: _ratingSetId, rating: 7.5m));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestRating(id: _ratingClearId, rating: null));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestAdd(id: _addRequestId, status: BggWriteRequestStatus.Sent) with { CollectionItemId = _addedItemId });
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestRemove(id: _leftoverRemoveId, collectionItemId: _leftoverItemId));
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestRemove(id: _addedRemoveId, collectionItemId: _addedItemId));
	}

	[Fact]
	[Trait("AC", "136UC8")]
	public async Task Handle_AddLookupAndRemoveSucceed_ReturnsTheSummaryOfTheRun()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);

		var result = await RunToTheEndAsync();

		result.RunId.ShouldBe(LoggedRunId());
		result.BggId.ShouldBe(_bggId);
		result.GameName.ShouldBe("Action Test");
		result.CollectionItemId.ShouldBe(_addedItemId);
		result.RemovedCollectionItemIds.ShouldBe([_leftoverItemId, _addedItemId]);
		result.RequestIds.ShouldBe([_leftoverRemoveId, _addRequestId, _ratingSetId, _ratingClearId, _weightSetId, _weightClearId, _ageSetId, _ageClearId, _addedRemoveId]);
	}

	[Fact]
	[Trait("AC", "136UC9")]
	public async Task Handle_AddedItemNeverListed_FailureNamesTheStepAndTheIdsUsed()
	{
		_context.Services.TestCollectionLists();

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldBe(
			$"Run {LoggedRunId()}, BGG id {_bggId}, step collection item id lookup, write requests {_addRequestId}, collection items {_addedItemId}: "
			+ "BGG live write failed at step 'collection item id lookup': LookupFailed. Action Test was not listed after the add.");
	}

	[Fact]
	[Trait("AC", "136UC9")]
	public async Task Handle_RemoveFails_FailureNamesEveryRequestAndItemSoFar()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId]);
		RemoveOfTheAddedItemFails("BGG remove failed with status 500: Boom");

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldBe(
			$"Run {LoggedRunId()}, BGG id {_bggId}, step remove, write requests {_leftoverRemoveId}, {_addRequestId}, {_ratingSetId}, {_ratingClearId}, {_weightSetId}, {_weightClearId}, {_ageSetId}, {_ageClearId}, {_addedRemoveId}, "
			+ $"collection items {_addedItemId}, {_leftoverItemId}: "
			+ "BGG live write failed at step 'remove': Outage. BGG remove failed with status 500: Boom");
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task Handle_RatingSentAndReadBack_QueuesTheSetRatingOnTheAddedItem()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);

		await RunToTheEndAsync();

		_context.Services.BggTestWriteQueueMock.Verify(
			q => q.QueueRatingAsync(_bggId, _addedItemId, 7.5m, It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Services.BggTestCollectionReaderMock.Verify(
			r => r.ReadRatingAsync(_addedItemId, It.IsAny<CancellationToken>()),
			Times.Exactly(2));
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task Handle_RatingReadBackIsWrong_FailsTheRatingStep()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId]);
		_context.Services.TestRatingReads(8m);

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldContain("step rating");
		exception.Message.ShouldContain("The rating read back is 8, not 7.5.");
	}

	[Fact]
	[Trait("AC", "192UC8")]
	public async Task Handle_ClearQueuedAfterTheRating_QueuesANullRatingOnTheAddedItem()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);

		await RunToTheEndAsync();

		_context.Services.BggTestWriteQueueMock.Verify(
			q => q.QueueRatingAsync(_bggId, _addedItemId, null, It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "192UC8")]
	public async Task Handle_RatingStillThereAfterTheClear_FailsTheRatingStep()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId]);
		_context.Services.TestRatingReads(7.5m, 7.5m);

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldContain("step rating");
		exception.Message.ShouldContain("The rating read back is 7.5, not empty.");
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task Handle_WeightVoteSentAndReadBack_QueuesTheVoteOnTheGame()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);

		await RunToTheEndAsync();

		_context.Services.BggTestWriteQueueMock.Verify(
			q => q.QueueWeightVoteAsync(_bggId, 3, It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Services.BggTestCollectionReaderMock.Verify(
			r => r.ReadWeightVoteAsync(_bggId, It.IsAny<CancellationToken>()),
			Times.Exactly(2));
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_ClearQueuedAfterTheWeightVote_QueuesANullVoteOnTheGame()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);

		await RunToTheEndAsync();

		_context.Services.BggTestWriteQueueMock.Verify(
			q => q.QueueWeightVoteAsync(_bggId, null, It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task Handle_WeightVoteReadBackIsWrong_FailsTheWeightVoteStepAndClearsTheVote()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);
		_context.Services.TestWeightVoteReads(2, null);

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldContain("step weight vote");
		exception.Message.ShouldContain("The weight vote read back is 2, not 3.");
		_context.Services.BggTestWriteQueueMock.Verify(
			q => q.QueueWeightVoteAsync(_bggId, null, It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_WeightVoteStepFails_CancelsTheUnsentVoteRequestsBeforeItQueuesTheCleanupClear()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);
		_context.Services.TestWeightVoteReads(2, null);
		var calls = new List<string>();
		_context.Services.BggTestWriteQueueMock
			.Setup(q => q.CancelWeightVoteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
			.Callback((Guid id, CancellationToken _) => calls.Add(id == _weightSetId ? "cancel-vote" : "cancel-other"))
			.ReturnsAsync(true);
		_context.Services.BggTestWriteQueueMock
			.Setup(q => q.QueueWeightVoteAsync(_bggId, null, It.IsAny<CancellationToken>()))
			.Callback((int _, int? _, CancellationToken _) => calls.Add("queue-clear"))
			.ReturnsAsync(_weightClearId);

		await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		calls.ShouldBe(["cancel-vote", "queue-clear"]);
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_WeightVoteStillThereAfterTheClear_FailsTheWeightVoteStep()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);
		_context.Services.TestWeightVoteReads(3, 3, null);

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldContain("step weight vote");
		exception.Message.ShouldContain("The weight vote read back is 3, not empty.");
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task Handle_AgeVoteSentAndReadBack_PreparesAMaximumAgeThenQueuesTheVoteAndReadsBothAges()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);

		await RunToTheEndAsync();

		_context.Services.BggTestCollectionReaderMock.Verify(r => r.PrepareMaximumAgeAsync(_bggId, 14, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.BggTestWriteQueueMock.Verify(q => q.QueueAgeVoteAsync(_bggId, 10, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.BggTestCollectionReaderMock.Verify(r => r.ReadAgeVotesAsync(_bggId, It.IsAny<CancellationToken>()), Times.Exactly(4));
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_ClearQueuedAfterTheAgeVote_QueuesANullVoteThenCleansThePoll()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);

		await RunToTheEndAsync();

		_context.Services.BggTestWriteQueueMock.Verify(q => q.QueueAgeVoteAsync(_bggId, null, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.BggTestCollectionReaderMock.Verify(r => r.ClearAgePollAsync(_bggId, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task Handle_AgeReadBackIsWrong_FailsTheAgeVoteStepAndCleansThePollAfterCancellingTheUnsentRequests()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);
		_context.Services.TestAgeVoteReads((null, 14), (8, 14));
		var calls = new List<string>();
		_context.Services.BggTestWriteQueueMock
			.Setup(q => q.CancelAgeVoteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
			.Callback((Guid id, CancellationToken _) => calls.Add(id == _ageSetId ? "cancel-vote" : "cancel-other"))
			.ReturnsAsync(true);
		_context.Services.BggTestCollectionReaderMock
			.Setup(r => r.ClearAgePollAsync(_bggId, It.IsAny<CancellationToken>()))
			.Callback((int _, CancellationToken _) => calls.Add("clear-poll"))
			.Returns(Task.CompletedTask);

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldContain("step age vote");
		exception.Message.ShouldContain("The age votes read back are 8/14, not 10/14.");
		calls.ShouldBe(["cancel-vote", "clear-poll"]);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_AgeVoteStillThereAfterTheClear_FailsTheAgeVoteStep()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId], []);
		_context.Services.TestAgeVoteReads((null, 14), (10, 14), (10, 14));

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldContain("step age vote");
		exception.Message.ShouldContain("The age votes read back are 10/14, not empty/14.");
	}

	[Fact]
	[Trait("AC", "136UC10")]
	public async Task Handle_AccountRefused_FailureNamesTheRunAndTheReason()
	{
		_context.Services.TestAccountRefuses("these settings are missing: BGG_TEST_PASSWORD.");

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldBe(
			$"Run {LoggedRunId()}, BGG id {_bggId}: The live BGG write test refuses to run: these settings are missing: BGG_TEST_PASSWORD.");
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public async Task Handle_WriteErrorRepeatsTheAccountValues_NeitherMessageNorLogHoldsOne()
	{
		_context.Services.TestCollectionLists([_leftoverItemId], [], [_addedItemId]);
		RemoveOfTheAddedItemFails($"BGG remove failed with status 500: {_context.Secrets.Echoed()}");

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		ShouldHoldNoAccountValue(exception.Message);
		ShouldHoldNoAccountValue(_context.Services.LiveTestRecords().ShouldHaveSingleItem().Error!);
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public async Task Handle_RefusalNamesTheTestUsername_ThrownMessageMasksIt()
	{
		_context.Services.TestAccountRefuses($"the BGG username '{_context.Secrets.TestUsername}' is not on the list.");

		var exception = await Should.ThrowAsync<BggLiveTestFailedException>(RunToTheEndAsync);

		exception.Message.ShouldEndWith("the BGG username '***' is not on the list.");
		ShouldHoldNoAccountValue(exception.Message);
	}

	private void RemoveOfTheAddedItemFails(string error)
	{
		_context.Repositories.Finds(BggWriteRequestFactory.CreateTestRemove(id: _addedRemoveId, collectionItemId: _addedItemId, status: BggWriteRequestStatus.Failed));
		_context.Repositories.ErrorIs(_addedRemoveId, error);
	}

	private void ShouldHoldNoAccountValue(string text)
	{
		foreach (var value in _context.Secrets.All())
			text.ShouldNotContain(value, Case.Insensitive);
	}

	private Guid LoggedRunId()
	{
		using var payload = JsonDocument.Parse(_context.Services.LiveTestRecords().ShouldHaveSingleItem().Payload);
		return payload.RootElement.GetProperty("runId").GetGuid();
	}

	// Moves the fake clock on while the handler waits between two listings.
	private async Task<BggLiveTestResult> RunToTheEndAsync()
	{
		var run = _handler.Handle(new RunBggLiveTestCommand(), TestContext.Current.CancellationToken);
		for (var step = 0; step < 100 && !run.IsCompleted; step++)
		{
			_context.Time.Advance(TimeSpan.FromSeconds(5));
			await Task.WhenAny(run, Task.Delay(10, TestContext.Current.CancellationToken));
		}

		return await run;
	}
}