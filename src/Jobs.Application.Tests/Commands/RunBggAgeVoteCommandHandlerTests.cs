using GameCollection.Application.Abstractions;
using GameCollection.Application.Commands;
using Jobs.Application.Commands;
using Jobs.Application.Models;
using Jobs.Testing;
using Jobs.Testing.Factories;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using System.Text.Json;
using Xunit;

namespace Jobs.Application.Tests.Commands;

public sealed class RunBggAgeVoteCommandHandlerTests : IClassFixture<JobsTestFixture>
{
	private readonly JobsTestContext _context;
	private readonly RunBggAgeVoteCommandHandler _handler;

	public RunBggAgeVoteCommandHandlerTests(JobsTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RunBggAgeVoteCommandHandler>();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(Guid.NewGuid()));
		_context.Services.MarkOwnerValueSentReturns(true);
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task Handle_VoteWithNothingToKeep_SendsOnlyTheMinimumAgeThenMarksTheGameSentThenCompletes()
	{
		var request = StoredRequest(bggId: 230802, ageVote: 10);

		var run = await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.Finished);
		_context.Services.BggCollectionWriterMock.Verify(w => w.SetAgeVoteAsync("owner", 230802, 10, null, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.BggCollectionWriterMock.Verify(w => w.ReadMaximumAgeAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Services.BggCollectionWriterMock.Verify(w => w.ClearAgeVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueSentCommand>(c => c.GameId == request.GameId && c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Age), It.IsAny<CancellationToken>()),
			Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Sent);
		completion.Result.ShouldBe("age vote 10 sent");
		completion.CollectionItemId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_VoteThatReplacedAFailedClearWithARecordedMaximumAge_SendsTheMinimumAgeThenTheMaximumAgeAndNeverReadsBgg()
	{
		var request = StoredRequest(ageVote: 8, keptMaximumAge: 14);

		await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.SetAgeVoteAsync("owner", request.BggId, 8, 14, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.BggCollectionWriterMock.Verify(w => w.ReadMaximumAgeAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.Completions().ShouldHaveSingleItem().Result.ShouldBe("age vote 8 sent, maximum age 14 kept");
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_VoteWhoseValueWasRecordedAfterItWasCreated_PicksTheValueUpWhenItRuns()
	{
		var request = StoredRequest(ageVote: 8);
		_context.Repositories.BggWriteRequestRepositoryMock
			.Setup(r => r.CarryKeptMaximumAgeAsync(request.Id, It.IsAny<CancellationToken>()))
			.ReturnsAsync((true, (int?)14));

		await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.SetAgeVoteAsync("owner", request.BggId, 8, 14, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_ClearWithAMaximumAgeOnBgg_ReadsItRecordsItClearsThePollAndAnswersTheMaximumAgeAgain()
	{
		var request = StoredRequest(ageVote: null);
		var calls = new List<string>();
		_context.Services.BggCollectionWriterMock
			.Setup(w => w.ReadMaximumAgeAsync("owner", request.BggId, It.IsAny<CancellationToken>()))
			.Callback(() => calls.Add("read"))
			.ReturnsAsync(14);
		_context.Repositories.BggWriteRequestRepositoryMock
			.Setup(r => r.RecordKeptMaximumAgeAsync(request.Id, 14, It.IsAny<DateTimeOffset>(), CancellationToken.None))
			.Callback(() => calls.Add("record"))
			.ReturnsAsync(14);
		_context.Services.BggCollectionWriterMock
			.Setup(w => w.ClearAgeVoteAsync("owner", request.BggId, 14, It.IsAny<CancellationToken>()))
			.Callback(() => calls.Add("clear"))
			.Returns(Task.CompletedTask);

		await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		calls.ShouldBe(["read", "record", "clear"]);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Result.ShouldBe("age vote cleared, maximum age 14 kept");
		using var payload = JsonDocument.Parse(completion.Payload);
		payload.RootElement.GetProperty("keptMaximumAge").GetInt32().ShouldBe(14);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_SecondAttemptOfAClearWithARecordedMaximumAge_ReadsNothingAndAnswersTheRecordedValue()
	{
		var request = StoredRequest(ageVote: null, keptMaximumAge: 14, attempts: 1);

		await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 1), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.ReadMaximumAgeAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.BggWriteRequestRepositoryMock.Verify(
			r => r.RecordKeptMaximumAgeAsync(It.IsAny<Guid>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggCollectionWriterMock.Verify(w => w.ClearAgeVoteAsync("owner", request.BggId, 14, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_MaximumAgeCannotBeRead_SendsNoClearAndRecordsNothing()
	{
		var request = StoredRequest(ageVote: null);
		_context.Services.BggCollectionWriterMock
			.Setup(w => w.ReadMaximumAgeAsync("owner", request.BggId, It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("BGG owner values read failed with status 500: ***"));

		await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None));

		_context.Services.BggCollectionWriterMock.Verify(w => w.ClearAgeVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Repositories.BggWriteRequestRepositoryMock.Verify(
			r => r.RecordKeptMaximumAgeAsync(It.IsAny<Guid>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "195UC6")]
	public async Task Handle_ClearWithNoMaximumAgeOnBgg_RecordsNoneSendsOneClearAndNoAnswer()
	{
		var request = StoredRequest(ageVote: null);
		_context.Services.BggCollectionWriterMock
			.Setup(w => w.ReadMaximumAgeAsync("owner", request.BggId, It.IsAny<CancellationToken>()))
			.ReturnsAsync((int?)null);
		_context.Repositories.BggWriteRequestRepositoryMock
			.Setup(r => r.RecordKeptMaximumAgeAsync(request.Id, null, It.IsAny<DateTimeOffset>(), CancellationToken.None))
			.ReturnsAsync((int?)null);

		await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.ClearAgeVoteAsync("owner", request.BggId, null, It.IsAny<CancellationToken>()), Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Result.ShouldBe("age vote cleared");
		using var payload = JsonDocument.Parse(completion.Payload);
		payload.RootElement.GetProperty("keptMaximumAge").ValueKind.ShouldBe(JsonValueKind.Null);
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task Handle_RequestBehindAnUnsentEarlierRequest_WaitsAndSendsNothing()
	{
		var request = StoredRequest();
		_context.Repositories.HasUnfinishedEarlierRequest(request.Id, true);

		var run = await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.WaitingForEarlierRequest);
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetAgeVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "195UC4")]
	public async Task Handle_GameNoLongerInTheCollection_CompletesCancelledAndSendsNothing()
	{
		var request = StoredRequest();
		_context.Services.GameIs(null);

		var run = await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		run.Result!.Outcome.ShouldBe("game no longer in the collection");
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetAgeVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Cancelled);
	}

	[Fact]
	[Trait("AC", "195UC7")]
	public async Task Handle_RequestAlreadySent_SendsNothingWritesNothingAndStaysSent()
	{
		var request = StoredRequest(status: BggWriteRequestStatus.Sent);

		var run = await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		run.Result!.Outcome.ShouldBe("request already sent");
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetAgeVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.ClearAgeVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.BggWriteRequestRepositoryMock.Verify(
			r => r.StartAttemptAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task Handle_Success_CompletesOnceWithTheVoteAndNoKeptMaximumAgeInTheSecretFreePayload()
	{
		var request = StoredRequest(ageVote: 12);

		await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.JobType.ShouldBe("BGG age vote");
		completion.Account.ShouldBe("owner");
		completion.Error.ShouldBeNull();
		using var payload = JsonDocument.Parse(completion.Payload);
		payload.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray()
			.ShouldBe(["account", "ageVote", "bggId", "collectionItemId", "gameId", "keptMaximumAge", "kind", "name", "requestId"]);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("age");
		payload.RootElement.GetProperty("ageVote").GetInt32().ShouldBe(12);
		payload.RootElement.GetProperty("keptMaximumAge").ValueKind.ShouldBe(JsonValueKind.Null);
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task Handle_FailureOnTheFinalAttempt_CompletesOnceAsFailedWithTheValueRecordedBeforeTheAttempt()
	{
		var request = StoredRequest(ageVote: 12);
		_context.Services.BggAgeVoteThrows(new InvalidOperationException("BGG age vote failed with status 500: ***"));

		await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggAgeVoteCommand(request.Id, 2), CancellationToken.None));

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Failed);
		completion.Error.ShouldBe("BGG age vote failed with status 500: ***");
		using var payload = JsonDocument.Parse(completion.Payload);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("age");
		payload.RootElement.GetProperty("ageVote").GetInt32().ShouldBe(12);
		payload.RootElement.GetProperty("keptMaximumAge").ValueKind.ShouldBe(JsonValueKind.Null);
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[Trait("AC", "195UC8")]
	public async Task Handle_VoteNotStoredOnANonFinalAttempt_LogsTheAttemptMarksTheGamePendingAndIsNotSent(int retryCount)
	{
		var request = StoredRequest();
		_context.Services.BggAgeVoteThrows(new InvalidOperationException("BGG age vote was not stored."));

		await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggAgeVoteCommand(request.Id, retryCount), CancellationToken.None));

		_context.Repositories.LoggedAttempts().ShouldHaveSingleItem().Error.ShouldBe("BGG age vote was not stored.");
		_context.Repositories.Completions().ShouldBeEmpty();
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValuePendingCommand>(c => c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Age), CancellationToken.None),
			Times.Once);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValueSentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task Handle_FinalAttemptOfAnOwnerRequest_CompletesFailedMarksTheGameFailedAndKeepsTheVote()
	{
		var request = StoredRequest();
		_context.Services.BggAgeVoteThrows(new InvalidOperationException("BGG age vote was not stored."));

		var exception = await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggAgeVoteCommand(request.Id, 2), CancellationToken.None));

		exception.InnerException.ShouldBeOfType<InvalidOperationException>();
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueFailedCommand>(c => c.GameId == request.GameId && c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Age), CancellationToken.None),
			Times.Once);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValueSentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task Handle_BggUnavailableForAnOwnerRequest_KeepsItQueuedAndMarksTheGameWaiting()
	{
		var request = StoredRequest();
		_context.Services.BggAgeVoteThrows(new BggWriteUnavailableJobException("BGG age vote was unavailable.", new HttpRequestException()));

		var run = await _handler.Handle(new RunBggAgeVoteCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.WaitingForBgg);
		_context.Repositories.Completions().ShouldBeEmpty();
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueWaitingCommand>(c => c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Age), CancellationToken.None),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "195UC8")]
	public async Task Handle_FinalAttemptOfATestAccountRequest_TellsNoGame()
	{
		var request = BggWriteRequestFactory.CreateAgeVote() with { Account = "test" };
		_context.Repositories.HasStored(request);
		_context.Services.BggAgeVoteThrows(new InvalidOperationException("BGG age vote was not stored."));

		await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggAgeVoteCommand(request.Id, 2), CancellationToken.None));

		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<IRequest<bool>>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	private BggWriteRequest StoredRequest(
		int bggId = BggWriteRequestFactory.DefaultBggId,
		int? ageVote = 10,
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0,
		int? keptMaximumAge = null)
	{
		var request = BggWriteRequestFactory.CreateAgeVote(bggId: bggId, ageVote: ageVote, status: status, attempts: attempts, keptMaximumAge: keptMaximumAge);
		_context.Repositories.HasStored(request);
		return request;
	}
}
