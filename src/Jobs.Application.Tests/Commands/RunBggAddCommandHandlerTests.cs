using GameCollection.Application.Commands;
using GameCollection.Application.Queries;
using Jobs.Application.Commands;
using Jobs.Application.Models;
using Jobs.Testing;
using Jobs.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using System.Text.Json;
using Xunit;

namespace Jobs.Application.Tests.Commands;

public sealed class RunBggAddCommandHandlerTests : IClassFixture<JobsTestFixture>
{
	private readonly JobsTestContext _context;
	private readonly RunBggAddCommandHandler _handler;

	public RunBggAddCommandHandlerTests(JobsTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RunBggAddCommandHandler>();
	}

	[Fact]
	[Trait("AC", "111UC6")]
	public async Task Handle_BggAccepts_MarksTheGameSentThenCompletesTheRequestSent()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddReturns(555);
		_context.Services.MarkSentReturns(true);

		await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.AddAsync(request.Account, request.BggId, request.Name, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.MediatorMock.Verify(m => m.Send(new MarkGameBggSentCommand(request.GameId!.Value, 555), It.IsAny<CancellationToken>()), Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Sent);
		completion.CollectionItemId.ShouldBe(555);
	}

	[Fact]
	[Trait("AC", "191UC13")]
	public async Task Handle_BggAccepts_QueuesOneOwnerImportAfterTheRequestIsCompleted()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddReturns(555);
		_context.Services.MarkSentReturns(true);
		var order = new List<string>();
		_context.Repositories.BggWriteRequestRepositoryMock
			.Setup(r => r.CompleteAsync(It.IsAny<BggWriteCompletion>(), It.IsAny<CancellationToken>()))
			.Callback(() => order.Add("completed"))
			.Returns(Task.CompletedTask);
		_context.Services.BggOwnerImportQueueMock
			.Setup(q => q.QueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
			.Callback(() => order.Add("queued"))
			.Returns(Task.CompletedTask);

		await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggOwnerImportQueueMock.Verify(q => q.QueueImportAsync(request.GameId!.Value, It.IsAny<CancellationToken>()), Times.Once);
		order.ShouldBe(["completed", "queued"]);
	}

	[Fact]
	[Trait("AC", "191UC13")]
	public async Task Handle_ItemAlreadyOnBgg_QueuesOneOwnerImport()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggFindReturns(4242);
		_context.Services.MarkSentReturns(true);

		await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggOwnerImportQueueMock.Verify(q => q.QueueImportAsync(request.GameId!.Value, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "191UC13")]
	public async Task Handle_QueueingTheImportFails_StillCompletesTheRequestSentAndMarksNothingFailed()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddReturns(555);
		_context.Services.MarkSentReturns(true);
		_context.Services.BggOwnerImportQueueMock
			.Setup(q => q.QueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("queue down"));

		await _handler.Handle(new RunBggAddCommand(request.Id, 2), CancellationToken.None);

		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Sent);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkGameBggFailedCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "191UC13")]
	public async Task Handle_GameAlreadySentOrAddFails_QueuesNoOwnerImport()
	{
		var sent = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(sent.GameId!.Value, bggStatus: "sent"));
		await _handler.Handle(new RunBggAddCommand(sent.Id, 0), CancellationToken.None);

		var failing = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(failing.GameId!.Value));
		_context.Services.BggAddThrows(new InvalidOperationException("BGG down"));
		await Should.ThrowAsync<BggWriteAttemptException>(() => _handler.Handle(new RunBggAddCommand(failing.Id, 0), CancellationToken.None));

		_context.Services.BggOwnerImportQueueMock.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task Handle_GameRemovedMeanwhile_CompletesCancelledWithoutCallingBgg()
	{
		var request = StoredRequest();
		_context.Services.GameIs(null);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.Finished);
		_context.Services.BggCollectionWriterMock.VerifyNoOtherCalls();
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Cancelled);
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task Handle_RequestCancelled_CallsNothingAndStartsNoAttempt()
	{
		var request = StoredRequest(status: BggWriteRequestStatus.Cancelled);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.Finished);
		_context.Services.BggCollectionWriterMock.VerifyNoOtherCalls();
		_context.Services.MediatorMock.VerifyNoOtherCalls();
		_context.Repositories.BggWriteRequestRepositoryMock.Verify(
			r => r.StartAttemptAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task Handle_RequestCancelledBetweenTheReadAndTheAttempt_CallsNothingOnBgg()
	{
		var request = StoredRequest();
		_context.Repositories.IsNoLongerPending(request.Id);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.Finished);
		_context.Services.BggCollectionWriterMock.VerifyNoOtherCalls();
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Theory]
	[InlineData(0)]
	[InlineData(2)]
	[Trait("AC", "112UC4")]
	public async Task Handle_ItemAlreadyOnBgg_MarksTheGameSentWithItAndDoesNotAddAgain(int retryCount)
	{
		var request = StoredRequest(attempts: retryCount);
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggFindReturns(4242);
		_context.Services.MarkSentReturns(true);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, retryCount), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.Finished);
		_context.Services.BggCollectionWriterMock.Verify(w => w.AddAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Services.MediatorMock.Verify(m => m.Send(new MarkGameBggSentCommand(request.GameId!.Value, 4242), It.IsAny<CancellationToken>()), Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Sent);
		completion.CollectionItemId.ShouldBe(4242);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(2)]
	[Trait("AC", "112UC6")]
	public async Task Handle_EarlierRequestUnfinished_WaitsWithoutAnAttemptOrAnyCall(int retryCount)
	{
		var request = StoredRequest();
		_context.Repositories.HasUnfinishedEarlierRequest(request.Id, true);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, retryCount), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.WaitingForEarlierRequest);
		_context.Services.BggCollectionWriterMock.VerifyNoOtherCalls();
		_context.Services.MediatorMock.VerifyNoOtherCalls();
		_context.Repositories.BggWriteRequestRepositoryMock.Verify(
			r => r.StartAttemptAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Theory]
	[InlineData(2)]
	[InlineData(5)]
	[Trait("AC", "111UC8")]
	public async Task Handle_BggFailsOnTheFinalAttempt_MarksTheGameFailedCompletesFailedAndRethrows(int retryCount)
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddThrows(new InvalidOperationException("BGG down"));

		var exception = await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, retryCount), CancellationToken.None));

		exception.ShouldNameTheAttempt<InvalidOperationException>(request, 1, "BGG down");
		_context.Services.MediatorMock.Verify(m => m.Send(new MarkGameBggFailedCommand(request.GameId!.Value), It.IsAny<CancellationToken>()), Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Failed);
		completion.Error.ShouldBe("BGG down");
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[Trait("AC", "111UC8")]
	public async Task Handle_BggFailsOnAnEarlierAttempt_RethrowsAndMarksNothing(int retryCount)
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddThrows(new InvalidOperationException("BGG down"));

		var exception = await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, retryCount), CancellationToken.None));

		exception.ShouldNameTheAttempt<InvalidOperationException>(request, 1, "BGG down");

		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkGameBggFailedCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC8")]
	public async Task Handle_LookupSaysBggIsUnavailable_FailsTheAttemptLikeAnyOtherError()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggCollectionWriterMock
			.Setup(w => w.FindCollectionItemIdAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggWriteUnavailableJobException("BGG lookup was unavailable.", new HttpRequestException()));

		await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None));

		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkGameBggFailedCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC8")]
	public async Task Handle_BggTimesOutWithAnUncancelledToken_FailsTheAttemptLikeAnyOtherError()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddThrows(new BggWriteUnavailableJobException("BGG add timed out.", new TaskCanceledException()));

		await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None));

		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC8")]
	public async Task Handle_RecordingTheAttemptFailsOnTheFinalAttempt_StillMarksTheGameFailedAndCompletesFailed()
	{
		var request = StoredRequest();
		_context.Repositories.BggWriteRequestRepositoryMock
			.Setup(r => r.StartAttemptAsync(request.Id, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("jobs database down"));

		var exception = await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 2), CancellationToken.None));

		exception.ShouldNameTheAttempt<InvalidOperationException>(request, 1, "jobs database down");

		_context.Services.MediatorMock.Verify(m => m.Send(new MarkGameBggFailedCommand(request.GameId!.Value), It.IsAny<CancellationToken>()), Times.Once);
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Failed);
		_context.Services.BggCollectionWriterMock.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "111UC8")]
	public async Task Handle_TheGameQueryFailsOnTheFinalAttempt_StillMarksTheGameFailedAndCompletesFailed()
	{
		var request = StoredRequest();
		_context.Services.GameQueryThrows(new InvalidOperationException("bgci database down"));

		var exception = await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 2), CancellationToken.None));

		exception.ShouldNameTheAttempt<InvalidOperationException>(request, 1, "bgci database down");

		_context.Services.MediatorMock.Verify(m => m.Send(new MarkGameBggFailedCommand(request.GameId!.Value), It.IsAny<CancellationToken>()), Times.Once);
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Failed);
	}

	[Fact]
	[Trait("AC", "111UC8")]
	public async Task Handle_MarkingFailedFailsOnTheFinalAttempt_ThatExceptionReplacesTheOriginalAndNothingIsCompleted()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddThrows(new InvalidOperationException("BGG down"));
		_context.Services.MediatorMock
			.Setup(m => m.Send(It.IsAny<MarkGameBggFailedCommand>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new TimeoutException("bgci database down"));

		await Should.ThrowAsync<TimeoutException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 2), CancellationToken.None));

		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC8")]
	public async Task Handle_ShutdownCancelsTheJobOnTheFinalAttempt_MarksNothing()
	{
		var request = StoredRequest();
		using var cts = new CancellationTokenSource();
		await cts.CancelAsync();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddThrows(new OperationCanceledException(cts.Token));

		await Should.ThrowAsync<OperationCanceledException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 2), cts.Token));

		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkGameBggFailedCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC9")]
	public async Task Handle_FailedAddRetriedAndAccepted_MarksTheGameSentAndCompletesTheRequestSent()
	{
		var request = StoredRequest(status: BggWriteRequestStatus.Failed, attempts: 3);
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value, bggStatus: "failed"));
		_context.Services.BggAddReturns(777);
		_context.Services.MarkSentReturns(true);

		await _handler.Handle(new RunBggAddCommand(request.Id, 2), CancellationToken.None);

		_context.Services.MediatorMock.Verify(m => m.Send(new MarkGameBggSentCommand(request.GameId!.Value, 777), It.IsAny<CancellationToken>()), Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Sent);
		completion.Attempts.ShouldBe(4);
	}

	[Fact]
	[Trait("AC", "111UC10")]
	public async Task Handle_GameAlreadySent_DoesNotCallBggAndCompletesTheRequestSent()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value, bggStatus: "sent"));

		await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.VerifyNoOtherCalls();
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkGameBggSentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Sent);
	}

	[Fact]
	[Trait("AC", "111UC10")]
	public async Task Handle_RequestAlreadySent_CallsNothing()
	{
		var request = StoredRequest(status: BggWriteRequestStatus.Sent);

		await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.VerifyNoOtherCalls();
		_context.Services.MediatorMock.VerifyNoOtherCalls();
		_context.Repositories.BggWriteRequestRepositoryMock.Verify(
			r => r.StartAttemptAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC16")]
	public async Task Handle_RequestNoLongerExists_CallsNothing()
	{
		await _handler.Handle(new RunBggAddCommand(Guid.NewGuid(), 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.VerifyNoOtherCalls();
		_context.Services.MediatorMock.VerifyNoOtherCalls();
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC11")]
	public async Task Handle_Success_CompletesOnceWithTheLogFieldsAndASecretFreePayload()
	{
		var request = StoredRequest(name: "Azul", bggId: 230802, attempts: 1);
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddReturns(555);
		_context.Services.MarkSentReturns(true);
		var start = _context.Time.GetUtcNow();

		await _handler.Handle(new RunBggAddCommand(request.Id, 1), CancellationToken.None);

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.JobType.ShouldBe("BGG add");
		completion.Account.ShouldBe("owner");
		completion.Result.ShouldNotBeNullOrWhiteSpace();
		completion.Error.ShouldBeNull();
		completion.Attempts.ShouldBe(2);
		completion.StartedAt.ShouldBe(start);
		completion.EndedAt.ShouldBeGreaterThanOrEqualTo(completion.StartedAt);
		PayloadKeys(completion).ShouldBe(["account", "bggId", "collectionItemId", "gameId", "kind", "name", "requestId"]);
		using var payload = JsonDocument.Parse(completion.Payload);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("add");
		payload.RootElement.GetProperty("bggId").GetInt32().ShouldBe(230802);
		payload.RootElement.GetProperty("name").GetString().ShouldBe("Azul");
	}

	[Fact]
	[Trait("AC", "111UC11")]
	public async Task Handle_FinalFailure_CompletesOnceWithTheErrorAndASecretFreePayload()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddThrows(new InvalidOperationException("BGG add failed with status 500: ***"));

		await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 2), CancellationToken.None));

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.JobType.ShouldBe("BGG add");
		completion.Account.ShouldBe("owner");
		completion.Error.ShouldBe("BGG add failed with status 500: ***");
		completion.Result.ShouldBeNull();
		PayloadKeys(completion).ShouldBe(["account", "bggId", "collectionItemId", "gameId", "kind", "name", "requestId"]);
	}

	[Fact]
	[Trait("AC", "183UC17")]
	public async Task Handle_NoGameRow_AddsWithoutReadingOrMarkingTheGame()
	{
		var request = StoredTestRequest();
		_context.Services.BggFindReturns(null);
		_context.Services.BggAddReturns(555);

		await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.AddAsync("test", request.BggId, request.Name, It.IsAny<CancellationToken>()), Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Sent);
		completion.CollectionItemId.ShouldBe(555);
		completion.Account.ShouldBe("test");
		VerifyNoGameAccess();
	}

	[Fact]
	[Trait("AC", "183UC17")]
	public async Task Handle_NoGameRowAlreadyOnBgg_RecordsSentWithoutMarkingTheGame()
	{
		var request = StoredTestRequest();
		_context.Services.BggFindReturns(4242);

		await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.AddAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Sent);
		completion.CollectionItemId.ShouldBe(4242);
		VerifyNoGameAccess();
	}

	[Fact]
	[Trait("AC", "183UC17")]
	public async Task Handle_NoGameRowFinalAttemptFails_RecordsFailedWithoutMarkingTheGame()
	{
		var request = StoredTestRequest();
		_context.Services.BggFindReturns(null);
		_context.Services.BggAddThrows(new InvalidOperationException("BGG down"));

		var exception = await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 2), CancellationToken.None));

		exception.Message.ShouldBe($"Write request {request.Id} (BGG id {request.BggId}) failed on attempt 1: BGG down");

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Failed);
		completion.Error.ShouldBe("BGG down");
		VerifyNoGameAccess();
	}

	[Fact]
	[Trait("AC", "136UC1")]
	public async Task Handle_NewItemAdded_ReturnsTheSummaryOfTheAdd()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddReturns(555);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Result.ShouldBe(new BggWriteJobResult(request.Id, "add", request.GameId, request.BggId, request.Name, 555, "owner", "added as collection item 555"));
		_context.Repositories.Completions().ShouldHaveSingleItem().Result.ShouldBe(run.Result!.Outcome);
	}

	[Fact]
	[Trait("AC", "136UC2")]
	public async Task Handle_BggAlreadyListsTheGame_ReturnsTheExistingItem()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggFindReturns(4242);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Result.ShouldBe(new BggWriteJobResult(request.Id, "add", request.GameId, request.BggId, request.Name, 4242, "owner", "already in the BGG collection as item 4242"));
		_context.Repositories.Completions().ShouldHaveSingleItem().Result.ShouldBe(run.Result!.Outcome);
	}

	[Fact]
	[Trait("AC", "136UC3")]
	public async Task Handle_RequestMissing_ReturnsThatItWasNotFound()
	{
		var requestId = Guid.NewGuid();

		var run = await _handler.Handle(new RunBggAddCommand(requestId, 0), CancellationToken.None);

		run.Result.ShouldBe(new BggWriteJobResult(requestId, null, null, null, null, null, null, "request not found"));
	}

	[Theory]
	[InlineData(BggWriteRequestStatus.Sent, "request already sent")]
	[InlineData(BggWriteRequestStatus.Cancelled, "request cancelled")]
	[Trait("AC", "136UC3")]
	public async Task Handle_RequestAlreadyClosed_ReturnsWhyWithTheIdsOfTheRequest(BggWriteRequestStatus status, string outcome)
	{
		var request = StoredRequest(status: status);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Result.ShouldBe(ResultWithoutAWrite(request, outcome));
	}

	[Fact]
	[Trait("AC", "136UC3")]
	public async Task Handle_RequestNoLongerPendingAtTheAttempt_ReturnsWhy()
	{
		var request = StoredRequest();
		_context.Repositories.IsNoLongerPending(request.Id);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Result.ShouldBe(ResultWithoutAWrite(request, "request no longer pending"));
	}

	[Fact]
	[Trait("AC", "136UC3")]
	public async Task Handle_GameNoLongerInTheCollection_ReturnsWhy()
	{
		var request = StoredRequest();
		_context.Services.GameIs(null);

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Result.ShouldBe(ResultWithoutAWrite(request, "game no longer in the collection"));
	}

	[Fact]
	[Trait("AC", "136UC3")]
	public async Task Handle_GameSentBefore_ReturnsWhy()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value, bggStatus: "sent"));

		var run = await _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None);

		run.Result.ShouldBe(ResultWithoutAWrite(request, "game already sent"));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[Trait("AC", "136UC6")]
	public async Task Handle_WriterThrowsBeforeTheFinalAttempt_NamesTheIdsAndTheAttempt(int retryCount)
	{
		var request = StoredRequest(attempts: retryCount);
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		var error = new InvalidOperationException("BGG down");
		_context.Services.BggAddThrows(error);

		var exception = await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, retryCount), CancellationToken.None));

		exception.Message.ShouldBe($"Write request {request.Id} (game {request.GameId}, BGG id {request.BggId}) failed on attempt {retryCount + 1}: BGG down");
		exception.InnerException.ShouldBeSameAs(error);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "136UC6")]
	public async Task Handle_WriterEndsTheAttemptsEarly_KeepsTheFinalAttemptExceptionType()
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		var error = new BggFinalAttemptException("BGG login failed", new InvalidOperationException("rejected"));
		_context.Services.BggAddThrows(error);

		var exception = await Should.ThrowAsync<BggFinalAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 0), CancellationToken.None));

		exception.Message.ShouldBe($"Write request {request.Id} (game {request.GameId}, BGG id {request.BggId}) failed on attempt 1: BGG login failed");
		exception.InnerException.ShouldBeSameAs(error);
		_context.Repositories.Completions().ShouldHaveSingleItem().Error.ShouldBe("BGG login failed");
	}

	[Fact]
	[Trait("AC", "136UC7")]
	public async Task Handle_WriterThrowsOnTheFinalAttempt_NamesTheIdsAndRecordsTheOriginalError()
	{
		var request = StoredRequest(attempts: 2);
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddThrows(new InvalidOperationException("BGG down"));

		var exception = await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, 2), CancellationToken.None));

		exception.Message.ShouldBe($"Write request {request.Id} (game {request.GameId}, BGG id {request.BggId}) failed on attempt 3: BGG down");
		_context.Repositories.Completions().ShouldHaveSingleItem().Error.ShouldBe("BGG down");
	}

	[Theory]
	[InlineData(0)]
	[InlineData(2)]
	[Trait("AC", "136UC11")]
	public async Task Handle_WriterErrorRepeatsTheAccountValues_ThrownMessageHoldsNone(int retryCount)
	{
		var request = StoredRequest();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(request.GameId!.Value));
		_context.Services.BggAddThrows(new InvalidOperationException($"BGG add failed: {_context.Secrets.Echoed()}"));

		var exception = await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAddCommand(request.Id, retryCount), CancellationToken.None));

		exception.Message.ShouldEndWith("BGG add failed: *** *** *** *** *** ***");
		foreach (var value in _context.Secrets.All())
			exception.Message.ShouldNotContain(value, Case.Insensitive);
	}

	private static BggWriteJobResult ResultWithoutAWrite(BggWriteRequest request, string outcome) =>
		new(request.Id, "add", request.GameId, request.BggId, request.Name, null, request.Account, outcome);

	private BggWriteRequest StoredTestRequest()
	{
		var request = BggWriteRequestFactory.CreateTestAdd();
		_context.Repositories.HasStored(request);
		return request;
	}

	private void VerifyNoGameAccess()
	{
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<GetGameByIdQuery>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkGameBggSentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkGameBggFailedCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	private BggWriteRequest StoredRequest(
		string name = "Catan",
		int bggId = BggWriteRequestFactory.DefaultBggId,
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0)
	{
		var request = BggWriteRequestFactory.CreateAdd(name: name, bggId: bggId, status: status, attempts: attempts);
		_context.Repositories.HasStored(request);
		return request;
	}

	private static string[] PayloadKeys(BggWriteCompletion completion)
	{
		using var payload = JsonDocument.Parse(completion.Payload);
		return payload.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();
	}
}