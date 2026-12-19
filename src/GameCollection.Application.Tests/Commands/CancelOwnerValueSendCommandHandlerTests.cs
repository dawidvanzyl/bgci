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

public sealed class CancelOwnerValueSendCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly CancelOwnerValueSendCommandHandler _handler;

	public CancelOwnerValueSendCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<CancelOwnerValueSendCommandHandler>();
	}

	[Theory]
	[InlineData(OwnerValueSendState.Pending)]
	[InlineData(OwnerValueSendState.Failed)]
	[Trait("AC", "193UC6")]
	public async Task Handle_UnsentRating_CancelsTheRequestAndShowsTheLastRatingKnownFromBgg(OwnerValueSendState state)
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(9m, null, [], null), pendingRatingRequestId: requestId, ratingSendState: state, ratingKnownOnBgg: 7m);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>())).ReturnsAsync(OwnerValueCancelOutcome.Cancelled);

		await _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None);

		game.OwnerValues.Rating.ShouldBe(7m);
		game.PendingRatingRequestId.ShouldBeNull();
		game.RatingSendState.ShouldBeNull();
		_context.Repositories.CollectedGameRepositoryMock.Verify(r => r.UpdateOwnerValuesAsync(game, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "193UC7")]
	public async Task Handle_UnsentClear_PutsTheOldRatingBack()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(7m, null, [], null));
		game.ClearOwnerRating(requestId);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>())).ReturnsAsync(OwnerValueCancelOutcome.Cancelled);

		await _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None);

		game.OwnerValues.Rating.ShouldBe(7m);
		game.PendingRatingRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC8")]
	public async Task Handle_RequestAlreadySent_RefusesAndKeepsTheSentRatingWithNoChip()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(9m, null, [], null), pendingRatingRequestId: requestId, ratingKnownOnBgg: 7m);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>())).ReturnsAsync(OwnerValueCancelOutcome.NothingToCancel);

		await Should.ThrowAsync<NothingToSendException>(() => _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None));

		game.OwnerValues.Rating.ShouldBe(9m);
		game.PendingRatingRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public async Task Handle_GameIsSavedBeforeTheRequestIsCancelled()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(9m, null, [], null), pendingRatingRequestId: requestId, ratingKnownOnBgg: 7m);
		_context.Repositories.HasStored(game);
		var order = new List<string>();
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()))
			.Callback((CollectedGame g, CancellationToken _) => order.Add($"save:{g.PendingRatingRequestId is null}"));
		_context.Services.BggWriteQueueMock
			.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>()))
			.Callback(() => order.Add("cancel"))
			.ReturnsAsync(OwnerValueCancelOutcome.Cancelled);

		await _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None);

		order.ShouldBe(["save:True", "cancel"]);
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public async Task Handle_QueueThrows_RestoresTheRatingTheSendAndTheStateAndRethrows()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(9m, null, [], null), pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.Failed, ratingKnownOnBgg: 7m);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("jobs store is down"));

		await Should.ThrowAsync<InvalidOperationException>(() => _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None));

		game.OwnerValues.Rating.ShouldBe(9m);
		game.PendingRatingRequestId.ShouldBe(requestId);
		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
		game.RatingKnownOnBgg.ShouldBe(7m);
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public async Task Handle_QueueThrowsAfterANewerSave_LeavesTheNewerSendAlone()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(9m, null, [], null), pendingRatingRequestId: requestId, ratingKnownOnBgg: 7m);
		var newer = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: Guid.NewGuid());
		var loads = 0;
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.GetByIdAsync(game.Id, It.IsAny<CancellationToken>()))
			.ReturnsAsync(() => ++loads == 1 ? game : newer);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Rating, requestId, It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("jobs store is down"));

		await Should.ThrowAsync<InvalidOperationException>(() => _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None));

		_context.Repositories.CollectedGameRepositoryMock.Verify(r => r.UpdateOwnerValuesAsync(newer, It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC8")]
	public async Task Handle_GameHasNoUnsentRating_RefusesWithoutTouchingTheQueue()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<NothingToSendException>(() => _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Rating), CancellationToken.None));

		_context.Services.BggWriteQueueMock.Verify(q => q.CancelSendAsync(OwnerValueSendKind.Rating, It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_AgeRequestWithARecordedMaximumAge_RestoresTheGameExactlyAndRefuses()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(null, null, [], null),
			pendingAgeRequestId: requestId,
			ageSendState: OwnerValueSendState.Failed,
			ageKnownOnBgg: 8);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Age, requestId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(OwnerValueCancelOutcome.MaximumAgeAtRisk);

		await Should.ThrowAsync<AgeVoteNotCancellableException>(() => _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Age), CancellationToken.None));

		game.OwnerValues.AgeVote.ShouldBeNull();
		game.PendingAgeRequestId.ShouldBe(requestId);
		game.AgeSendState.ShouldBe(OwnerValueSendState.Failed);
		game.AgeKnownOnBgg.ShouldBe(8);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task Handle_AgeRequestWithNoRecordedMaximumAge_CancelsAsBefore()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(null, null, [], 14),
			pendingAgeRequestId: requestId,
			ageKnownOnBgg: 8);
		_context.Repositories.HasStored(game);
		_context.Services.BggWriteQueueMock
			.Setup(q => q.CancelSendAsync(OwnerValueSendKind.Age, requestId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(OwnerValueCancelOutcome.Cancelled);

		await _handler.Handle(new CancelOwnerValueSendCommand(game.Id.Value, OwnerValueSendKind.Age), CancellationToken.None);

		game.OwnerValues.AgeVote.ShouldBe(8);
		game.PendingAgeRequestId.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "193UC6")]
	public async Task Handle_UnknownGame_ThrowsKeyNotFound()
	{
		await Should.ThrowAsync<KeyNotFoundException>(() => _handler.Handle(new CancelOwnerValueSendCommand(Guid.NewGuid(), OwnerValueSendKind.Rating), CancellationToken.None));
	}
}