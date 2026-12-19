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

public sealed class OwnerValueSendWeightCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;

	public OwnerValueSendWeightCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task MarkSent_WeightRequestHoldsTheMark_DropsOnlyTheWeightMarkAndStoresTheGame()
	{
		var weightRequest = Guid.NewGuid();
		var ratingRequest = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(8m, 3, [], null),
			pendingRatingRequestId: ratingRequest,
			pendingWeightRequestId: weightRequest);
		_context.Repositories.HasStored(game);
		var handler = _context.ServiceProvider.GetRequiredService<MarkOwnerValueSentCommandHandler>();

		var result = await handler.Handle(new MarkOwnerValueSentCommand(game.Id.Value, weightRequest, OwnerValueSendKind.Weight), CancellationToken.None);

		result.ShouldBeTrue();
		game.PendingWeightRequestId.ShouldBeNull();
		game.PendingRatingRequestId.ShouldBe(ratingRequest);
		_context.Repositories.CollectedGameRepositoryMock.Verify(r => r.UpdateOwnerValuesAsync(game, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task MarkFailed_WeightRequestHoldsTheMark_SetsTheWeightStateToFailed()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingWeightRequestId: requestId);
		_context.Repositories.HasStored(game);
		var handler = _context.ServiceProvider.GetRequiredService<MarkOwnerValueFailedCommandHandler>();

		var result = await handler.Handle(new MarkOwnerValueFailedCommand(game.Id.Value, requestId, OwnerValueSendKind.Weight), CancellationToken.None);

		result.ShouldBeTrue();
		game.WeightSendState.ShouldBe(OwnerValueSendState.Failed);
		game.RatingSendState.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task MarkWaitingThenPending_WeightRequest_MovesTheWeightState()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingWeightRequestId: requestId);
		_context.Repositories.HasStored(game);

		await _context.ServiceProvider.GetRequiredService<MarkOwnerValueWaitingCommandHandler>()
			.Handle(new MarkOwnerValueWaitingCommand(game.Id.Value, requestId, OwnerValueSendKind.Weight), CancellationToken.None);
		game.WeightSendState.ShouldBe(OwnerValueSendState.WaitingForBgg);

		await _context.ServiceProvider.GetRequiredService<MarkOwnerValuePendingCommandHandler>()
			.Handle(new MarkOwnerValuePendingCommand(game.Id.Value, requestId, OwnerValueSendKind.Weight), CancellationToken.None);
		game.WeightSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task Retry_FailedWeightVote_ReopensItThroughTheQueueOfThatKind()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingWeightRequestId: requestId, weightSendState: OwnerValueSendState.Failed);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.RetrySendAsync(OwnerValueSendKind.Weight, requestId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(true);
		var handler = _context.ServiceProvider.GetRequiredService<RetryOwnerValueSendCommandHandler>();

		await handler.Handle(new RetryOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Weight), CancellationToken.None);

		game.WeightSendState.ShouldBe(OwnerValueSendState.Pending);
		_context.Services.BggWriteQueueMock.Verify(q => q.RetrySendAsync(OwnerValueSendKind.Weight, requestId, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task Retry_NoWeightSendWhileARatingIsUnsent_RefusesAndTouchesNothing()
	{
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: Guid.NewGuid(), ratingSendState: OwnerValueSendState.Failed);
		_context.Repositories.HasStored(game);
		var handler = _context.ServiceProvider.GetRequiredService<RetryOwnerValueSendCommandHandler>();

		await Should.ThrowAsync<NothingToSendException>(
			() => handler.Handle(new RetryOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Weight), CancellationToken.None));

		_context.Services.BggWriteQueueMock.Verify(
			q => q.RetrySendAsync(It.IsAny<OwnerValueSendKind>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
			Times.Never);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task Cancel_UnsentWeightVote_PutsTheVoteKnownFromBggBack()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(null, 5, [], null),
			pendingWeightRequestId: requestId,
			weightKnownOnBgg: 2);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Weight, requestId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(OwnerValueCancelOutcome.Cancelled);
		var handler = _context.ServiceProvider.GetRequiredService<CancelOwnerValueSendCommandHandler>();

		await handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Weight), CancellationToken.None);

		game.OwnerValues.WeightVote.ShouldBe(2);
		game.PendingWeightRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "194UC5")]
	public async Task Cancel_WeightRequestAlreadySent_KeepsTheSentVoteAndRefuses()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(null, 5, [], null),
			pendingWeightRequestId: requestId,
			weightKnownOnBgg: 2);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Weight, requestId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(OwnerValueCancelOutcome.NothingToCancel);
		var handler = _context.ServiceProvider.GetRequiredService<CancelOwnerValueSendCommandHandler>();

		await Should.ThrowAsync<NothingToSendException>(
			() => handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Weight), CancellationToken.None));

		game.OwnerValues.WeightVote.ShouldBe(5);
		game.PendingWeightRequestId.ShouldBeNull();
	}
}