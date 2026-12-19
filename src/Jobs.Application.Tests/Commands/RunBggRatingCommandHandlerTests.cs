using GameCollection.Application.Abstractions;
using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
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

public sealed class RunBggRatingCommandHandlerTests : IClassFixture<JobsTestFixture>
{
	private readonly JobsTestContext _context;
	private readonly RunBggRatingCommandHandler _handler;

	public RunBggRatingCommandHandlerTests(JobsTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RunBggRatingCommandHandler>();
		_context.Services.GameIs(CollectedGameDtoFactory.CreateFromBgg(Guid.NewGuid()));
		_context.Services.MarkOwnerValueSentReturns(true);
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task Handle_QueuedRequest_SendsTheRatingThenMarksTheGameSentThenCompletes()
	{
		var request = StoredRequest(collectionItemId: 777, rating: 8.5m);

		var run = await _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.Finished);
		_context.Services.BggCollectionWriterMock.Verify(w => w.SetRatingAsync("owner", 777, 8.5m, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueSentCommand>(c => c.GameId == request.GameId && c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Rating), It.IsAny<CancellationToken>()),
			Times.Once);
		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Sent);
		completion.Result.ShouldBe("rating 8.5 sent");
		completion.CollectionItemId.ShouldBe(777);
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task Handle_RequestHasNoCollectionItemId_FindsItByBggIdAndSendsToThatItem()
	{
		var request = StoredRequest(bggId: 230802, rating: 6m);
		_context.Services.BggFindReturns(888);

		await _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.FindCollectionItemIdAsync("owner", 230802, It.IsAny<CancellationToken>()), Times.Once);
		_context.Services.BggCollectionWriterMock.Verify(w => w.SetRatingAsync("owner", 888, 6m, It.IsAny<CancellationToken>()), Times.Once);
		_context.Repositories.Completions().ShouldHaveSingleItem().CollectionItemId.ShouldBe(888);
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task Handle_RequestBehindAnUnsentEarlierRequest_WaitsAndSendsNothing()
	{
		var request = StoredRequest(collectionItemId: 777);
		_context.Repositories.HasUnfinishedEarlierRequest(request.Id, true);

		var run = await _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.WaitingForEarlierRequest);
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetRatingAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task Handle_GameNoLongerInTheCollection_CompletesCancelledAndSendsNothing()
	{
		var request = StoredRequest(collectionItemId: 777);
		_context.Services.GameIs(null);

		var run = await _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None);

		run.Result!.Outcome.ShouldBe("game no longer in the collection");
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetRatingAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Cancelled);
	}

	[Fact]
	[Trait("AC", "192UC8")]
	public async Task Handle_ClearRequest_SendsANullRating()
	{
		var request = StoredRequest(collectionItemId: 777, rating: null);

		await _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None);

		_context.Services.BggCollectionWriterMock.Verify(w => w.SetRatingAsync("owner", 777, null, It.IsAny<CancellationToken>()), Times.Once);
		_context.Repositories.Completions().ShouldHaveSingleItem().Result.ShouldBe("rating cleared");
	}

	[Fact]
	[Trait("AC", "192UC9")]
	public async Task Handle_RequestAlreadySent_SendsNothingAndWritesNothing()
	{
		var request = StoredRequest(collectionItemId: 777, status: BggWriteRequestStatus.Sent);

		var run = await _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None);

		run.Result!.Outcome.ShouldBe("request already sent");
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetRatingAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.BggWriteRequestRepositoryMock.Verify(
			r => r.StartAttemptAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task Handle_RequestCancelled_FinishesCancelledAndSendsNothing()
	{
		var request = StoredRequest(collectionItemId: 777, status: BggWriteRequestStatus.Cancelled);

		var run = await _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None);

		run.Result!.Outcome.ShouldBe("request cancelled");
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetRatingAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "192UC10")]
	public async Task Handle_Success_CompletesOnceWithTheRatingInTheSecretFreePayload()
	{
		var request = StoredRequest(collectionItemId: 777, rating: 8.5m);

		await _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None);

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.JobType.ShouldBe("BGG rating");
		completion.Account.ShouldBe("owner");
		completion.Error.ShouldBeNull();
		using var payload = JsonDocument.Parse(completion.Payload);
		payload.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray()
			.ShouldBe(["account", "bggId", "collectionItemId", "gameId", "kind", "name", "rating", "requestId"]);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("rating");
		payload.RootElement.GetProperty("rating").GetDecimal().ShouldBe(8.5m);
		payload.RootElement.GetProperty("gameId").GetGuid().ShouldBe(request.GameId!.Value);
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[Trait("AC", "192UC10")]
	public async Task Handle_FailureOnANonFinalAttempt_LogsTheAttemptWithoutCompleting(int retryCount)
	{
		var request = StoredRequest(collectionItemId: 777);
		_context.Services.BggRatingThrows(new InvalidOperationException("BGG rating failed with status 500: ***"));

		await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggRatingCommand(request.Id, retryCount), CancellationToken.None));

		var attempt = _context.Repositories.LoggedAttempts().ShouldHaveSingleItem();
		attempt.JobType.ShouldBe("BGG rating");
		attempt.Error.ShouldBe("BGG rating failed with status 500: ***");
		attempt.Attempts.ShouldBe(1);
		_context.Repositories.Completions().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "192UC10")]
	public async Task Handle_FailureOnTheFinalAttempt_CompletesOnceAsFailedAndLogsNoSecondRecord()
	{
		var request = StoredRequest(collectionItemId: 777);
		_context.Services.BggRatingThrows(new InvalidOperationException("BGG rating failed with status 500: ***"));

		await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggRatingCommand(request.Id, 2), CancellationToken.None));

		var completion = _context.Repositories.Completions().ShouldHaveSingleItem();
		completion.Status.ShouldBe(BggWriteRequestStatus.Failed);
		completion.Error.ShouldBe("BGG rating failed with status 500: ***");
		_context.Repositories.LoggedAttempts().ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "192UC10")]
	public async Task Handle_GameHasNoCollectionItemOnBgg_FailsTheAttemptAndLogsIt()
	{
		var request = StoredRequest(bggId: 230802);
		_context.Services.BggFindReturns(null);

		var exception = await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None));

		exception.Message.ShouldContain("BGG has no collection item for bggId 230802");
		_context.Repositories.LoggedAttempts().ShouldHaveSingleItem();
		_context.Services.BggCollectionWriterMock.Verify(
			w => w.SetRatingAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC2")]
	public async Task Handle_FinalAttemptOfAnOwnerRequest_CompletesFailedMarksTheGameFailedAndKeepsTheRating()
	{
		var request = StoredRequest(collectionItemId: 777);
		_context.Services.BggRatingThrows(new InvalidOperationException("BGG rating failed with status 500: ***"));

		var exception = await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggRatingCommand(request.Id, 2), CancellationToken.None));

		exception.InnerException.ShouldBeOfType<InvalidOperationException>();
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Failed);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueFailedCommand>(c => c.GameId == request.GameId && c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Rating), CancellationToken.None),
			Times.Once);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValueSentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC2")]
	public async Task Handle_FinalAttemptOfATestAccountRequest_KeepsTheEarlierExceptionAndTellsNoGame()
	{
		var request = BggWriteRequestFactory.CreateRating(collectionItemId: 777) with { Account = "test" };
		_context.Repositories.HasStored(request);
		_context.Services.BggRatingThrows(new InvalidOperationException("BGG rating failed with status 500: ***"));

		await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggRatingCommand(request.Id, 2), CancellationToken.None));

		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValueFailedCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValuePendingCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC3")]
	public async Task Handle_SlowAttemptOnAFailedRequestThatSucceeds_CompletesSentAndMarksTheGameSent()
	{
		var request = StoredRequest(collectionItemId: 777, status: BggWriteRequestStatus.Failed, attempts: 3);

		var run = await _handler.Handle(new RunBggRatingCommand(request.Id, 5), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.Finished);
		_context.Repositories.Completions().ShouldHaveSingleItem().Status.ShouldBe(BggWriteRequestStatus.Sent);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueSentCommand>(c => c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Rating), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(2)]
	[Trait("AC", "193UC4")]
	public async Task Handle_BggUnavailableForAnOwnerRequest_KeepsItQueuedMarksTheGameWaitingAndWaits(int retryCount)
	{
		var request = StoredRequest(collectionItemId: 777);
		_context.Services.BggRatingThrows(new BggWriteUnavailableJobException("BGG rating was unavailable.", new HttpRequestException()));

		var run = await _handler.Handle(new RunBggRatingCommand(request.Id, retryCount), CancellationToken.None);

		run.Outcome.ShouldBe(BggJobOutcome.WaitingForBgg);
		_context.Repositories.Completions().ShouldBeEmpty();
		_context.Repositories.LoggedAttempts().ShouldHaveSingleItem().Error.ShouldBe("BGG unavailable");
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValueWaitingCommand>(c => c.GameId == request.GameId && c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Rating), CancellationToken.None),
			Times.Once);
		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValueFailedCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task Handle_BggUnavailableForATestAccountRequest_FailsTheAttemptLikeAnyOtherError()
	{
		var request = BggWriteRequestFactory.CreateRating(collectionItemId: 777) with { Account = "test" };
		_context.Repositories.HasStored(request);
		_context.Services.BggRatingThrows(new BggWriteUnavailableJobException("BGG rating was unavailable.", new HttpRequestException()));

		await Should.ThrowAsync<BggWriteAttemptException>(
			() => _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None));

		_context.Services.MediatorMock.Verify(m => m.Send(It.IsAny<MarkOwnerValueWaitingCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task Handle_RejectedAttemptOfAnOwnerRequest_MarksTheGamePendingAgain()
	{
		var request = StoredRequest(collectionItemId: 777);
		_context.Services.BggRatingThrows(new InvalidOperationException("BGG rating failed with status 500: ***"));

		await Should.ThrowAsync<OwnerValueSendException>(
			() => _handler.Handle(new RunBggRatingCommand(request.Id, 0), CancellationToken.None));

		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<MarkOwnerValuePendingCommand>(c => c.RequestId == request.Id && c.Kind == OwnerValueSendKind.Rating), CancellationToken.None),
			Times.Once);
	}

	private BggWriteRequest StoredRequest(
		int bggId = BggWriteRequestFactory.DefaultBggId,
		long? collectionItemId = null,
		decimal? rating = 8.5m,
		BggWriteRequestStatus status = BggWriteRequestStatus.Queued,
		int attempts = 0)
	{
		var request = BggWriteRequestFactory.CreateRating(bggId: bggId, collectionItemId: collectionItemId, rating: rating, status: status, attempts: attempts);
		_context.Repositories.HasStored(request);
		return request;
	}
}