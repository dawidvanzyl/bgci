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

public sealed class RunBggWeightVoteCommandHandlerTests : IClassFixture<JobsTestFixture>
{
	private readonly JobsTestContext _context;
	private readonly RunBggWeightVoteCommandHandler _handler;

	public RunBggWeightVoteCommandHandlerTests(JobsTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RunBggWeightVoteCommandHandler>();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(Guid.NewGuid()));
		_context.Services.MarkOwnerValueSentReturns(true);
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task Handle_QueuedRequest_SendsTheVoteWithNoCollectionItemThenMarksTheGameSentThenCompletes()
	{
		var request = StoredRequest(bggId: 230802, weightVote: 3);

		var run = await _handler.Handle(new RunBggWeightVoteCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.Finished);
		_context.Services.BggCollectionWriterMock.Verify(w => w.SetWeightVoteAsync("owner", 230802, 3, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.FindCollectionItemIdAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueSentCommand>(c => c.GameId == request.GameId && c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Weight), It.IsAny<CancellationToken>()),
			Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Sent);
		completion.Result.ShouldBe("weight vote 3 sent");
		completion.CollectionItemId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_ClearRequest_SendsANullVoteAndCompletesWithTheClearedResult()
	{
		var request = StoredRequest(weightVote: null);

		await _handler.Handle(new RunBggWeightVoteCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.SetWeightVoteAsync("owner", request.BggId, null, It.IsAny<CancellationToken>()), Times.Once);
		_context.Repositories.Completions().ShouldHaveSingleItem().Result.ShouldBe("weight vote cleared");
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task Handle_RequestBehindAnUnsentEarlierRequest_WaitsAndSendsNothing()
	{
		var request = StoredRequest();
		_context.Repositories.HasUnfinishedEarlierRequest(request.Id, true);

		var run = await _handler.Handle(new RunBggWeightVoteCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.WaitingForEarlierRequest);
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetWeightVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task Handle_GameNoLongerInTheCollection_CompletesCancelledAndSendsNothing()
	{
		var request = StoredRequest();
		_context.Services.GameIs(null);

		var run = await _handler.Handle(new RunBggWeightVoteCommand(request.Id, 0), CancellationToken.None);

		run.Result!.Outcome.ShouldBe("game no longer in the collection");
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetWeightVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Cancelled);
	}

	[Fact]
	[Trait("AC", "194UC7")]
	public async Task Handle_RequestAlreadySent_SendsNothingWritesNothingAndStaysSent()
	{
		var request = StoredRequest(status: BggWriteRequestStatus.Sent);

		var run = await _handler.Handle(new RunBggWeightVoteCommand(request.Id, 0), CancellationToken.None);

		run.Result!.Outcome.ShouldBe("request already sent");
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetWeightVoteAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.BggWriteRequestRepositoryMock.Verify(
			r => r.StartAttemptAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "194UC8")]
	public async Task Handle_Success_CompletesOnceWithTheVoteInTheSecretFreePayload()
	{
		var request = StoredRequest(weightVote: 4);

		await _handler.Handle(new RunBggWeightVoteCommand(request.Id, 0), CancellationToken.None);

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.JobType.ShouldBe("BGG weight vote");
		completion.Account.ShouldBe("owner");
		completion.Error.ShouldBeNull();
		using var payload = JsonDocument.Parse(completion.Payload);
		payload.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray()
			.ShouldBe(["account", "bggId", "collectionItemId", "gameId", "kind", "name", "requestId", "weightVote"]);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("weight");
		payload.RootElement.GetProperty("weightVote").GetInt32().ShouldBe(4);
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "194UC8")]
	public async Task Handle_FailureOnTheFinalAttempt_CompletesOnceAsFailedWithTheVoteInThePayload()
	{
		var request = StoredRequest(weightVote: 4);
		_context.Services.BggWeightVoteThrows(new InvalidOperationException("BGG weight vote failed with status 500: ***"));

		await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggWeightVoteCommand(request.Id, 2), CancellationToken.None));

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Failed);
		completion.Error.ShouldBe("BGG weight vote failed with status 500: ***");
		using var payload = JsonDocument.Parse(completion.Payload);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("weight");
		payload.RootElement.GetProperty("weightVote").GetInt32().ShouldBe(4);
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[Trait("AC", "194UC5")]
	public async Task Handle_VoteNotStoredOnANonFinalAttempt_LogsTheAttemptMarksTheGamePendingAndIsNotSent(int retryCount)
	{
		var request = StoredRequest();
		_context.Services.BggWeightVoteThrows(new InvalidOperationException("BGG weight vote was not stored."));

		await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggWeightVoteCommand(request.Id, retryCount), CancellationToken.None));

		_context.Repositories.LoggedAttempts().ShouldHaveSingleItem().Error.ShouldBe("BGG weight vote was not stored.");
		_context.Repositories.Completions().ShouldBeEmpty();
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValuePendingCommand>(c => c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Weight), CancellationToken.None),
			Times.Once);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValueSentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task Handle_FinalAttemptOfAnOwnerRequest_CompletesFailedMarksTheGameFailedAndKeepsTheVote()
	{
		var request = StoredRequest();
		_context.Services.BggWeightVoteThrows(new InvalidOperationException("BGG weight vote was not stored."));

		var exception = await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggWeightVoteCommand(request.Id, 2), CancellationToken.None));

		exception.InnerException.ShouldBeOfType<InvalidOperationException>();
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueFailedCommand>(c => c.GameId == request.GameId && c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Weight), CancellationToken.None),
			Times.Once);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValueSentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task Handle_BggUnavailableForAnOwnerRequest_KeepsItQueuedAndMarksTheGameWaiting()
	{
		var request = StoredRequest();
		_context.Services.BggWeightVoteThrows(new BggWriteUnavailableJobException("BGG weight vote was unavailable.", new HttpRequestException()));

		var run = await _handler.Handle(new RunBggWeightVoteCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.WaitingForBgg);
		_context.Repositories.Completions().ShouldBeEmpty();
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueWaitingCommand>(c => c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Weight), CancellationToken.None),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task Handle_FinalAttemptOfATestAccountRequest_TellsNoGame()
	{
		var request = BggWriteRequestFactory.CreateWeightVote() with { Account = "test" };
		_context.Repositories.HasStored(request);
		_context.Services.BggWeightVoteThrows(new InvalidOperationException("BGG weight vote was not stored."));

		await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggWeightVoteCommand(request.Id, 2), CancellationToken.None));

		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<IRequest<bool>>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	private BggWriteRequest StoredRequest(
		int bggId = BggWriteRequestFactory.DefaultBggId,
		int? weightVote = 3,
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0)
	{
		var request = BggWriteRequestFactory.CreateWeightVote(bggId: bggId, weightVote: weightVote, status: status, attempts: attempts);
		_context.Repositories.HasStored(request);
		return request;
	}
}
