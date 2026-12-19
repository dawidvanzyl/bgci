using GameCollection.Application.Abstractions;
using GameCollection.Application.Commands;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;
using GameCollection.Testing;
using GameCollection.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests.Commands;

public sealed class RetryOwnerValueSendCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly RetryOwnerValueSendCommandHandler _handler;

	public RetryOwnerValueSendCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RetryOwnerValueSendCommandHandler>();
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public async Task Handle_FailedSend_SavesPendingBeforeTheRequeueAndKeepsTheRating()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(8m, null, [], null), pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed);
		_context.Repositories.HasStored(game);
		var order = new List<string>();
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()))
			.Callback((CollectedGame g, CancellationToken _) => order.Add($"save:{g.RatingSendState}"));
		_context.Services.BggWriteQueueMock
			.Setup(q => q.RetrySendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>()))
			.Callback(() => order.Add("requeue"))
			.ReturnsAsync(true);

		await _handler.Handle(new RetryOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None);

		order.ShouldBe(["save:Pending", "requeue"]);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
		game.OwnerValues.Rating.ShouldBe(8m);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public async Task Handle_NothingWasRequeued_RestoresTheEarlierStateAndRefuses()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.RetrySendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(false);

		await Should.ThrowAsync<NothingToSendException>(() => _handler.Handle(new RetryOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None));

		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public async Task Handle_QueueThrows_RestoresTheEarlierStateAndRethrows()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.WaitingForBgg);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.RetrySendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("queue is down"));

		await Should.ThrowAsync<InvalidOperationException>(() => _handler.Handle(new RetryOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None));

		game.RatingSendState.ShouldBe(OwnerValueSendState.WaitingForBgg);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public async Task Handle_RatingWasSentBetweenTheSaveAndTheRequeue_LeavesTheGameAlone()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed);
		var sentGame = CollectedGameFactory.CreateStoredBgg();
		var loads = 0;
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.GetByIdAsync(game.Id, It.IsAny<CancellationToken>()))
			.ReturnsAsync(() => ++loads == 1 ? game : sentGame);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.RetrySendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(false);

		await Should.ThrowAsync<NothingToSendException>(() => _handler.Handle(new RetryOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None));

		_context.Repositories.CollectedGameRepositoryMock.Verify(r => r.UpdateOwnerValuesAsync(sentGame, It.IsAny<CancellationToken>()), Times.Never);
		sentGame.PendingRatingRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public async Task Handle_GameHasNoUnsentRating_RefusesWithoutTouchingTheQueue()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<NothingToSendException>(() => _handler.Handle(new RetryOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None));

		_context.Services.BggWriteQueueMock.Verify(q => q.RetrySendAsync(OwnerValueSendKind.Rating, It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC5")]
	public async Task Handle_UnknownGame_ThrowsKeyNotFound()
	{
		await Should.ThrowAsync<KeyNotFoundException>(() => _handler.Handle(new RetryOwnerValueSendCommand(Guid.NewGuid(), OwnerValueSendKind.Rating), CancellationToken.None));
	}
}