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

public sealed class ClearOwnerRatingCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly ClearOwnerRatingCommandHandler _handler;

	public ClearOwnerRatingCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<ClearOwnerRatingCommandHandler>();
	}

	[Fact]
	[Trait("AC", "192UC5")]
	public async Task Handle_GameWithARating_StoresNoRatingWithAPendingMarkAndQueuesANullRating()
	{
		var game = CollectedGameFactory.CreateStoredBgg(bggId: 230802, ownerValues: new OwnerValues(8m, 2, [], null));
		_context.Repositories.HasStored(game);

		await _handler.Handle(new ClearOwnerRatingCommand(game.Id.Value), CancellationToken.None);

		game.OwnerValues.Rating.ShouldBeNull();
		game.OwnerValues.WeightVote.ShouldBe(2);
		game.PendingRatingRequestId.ShouldNotBeNull();
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(game, It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueRatingAsync(game.PendingRatingRequestId!.Value, game.Id.Value, 230802, CollectedGameFactory.DefaultBggCollId, null, It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "192UC5")]
	public async Task Handle_GameWithNoRatingAndNothingPending_QueuesNothing()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await _handler.Handle(new ClearOwnerRatingCommand(game.Id.Value), CancellationToken.None);

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueRatingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<long?>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "192UC4")]
	public async Task Handle_GameAddedByHand_Throws()
	{
		var game = CollectedGameFactory.CreateManual();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<OwnerValueNeedsBggGameException>(
			() => _handler.Handle(new ClearOwnerRatingCommand(game.Id.Value), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "192UC5")]
	public async Task Handle_UnknownGame_ThrowsNotFound()
	{
		await Should.ThrowAsync<KeyNotFoundException>(
			() => _handler.Handle(new ClearOwnerRatingCommand(Guid.NewGuid()), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task Handle_QueueFails_RestoresTheOldRatingAndMarkAndRethrows()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(8m, null, [], null));
		_context.Repositories.HasStored(game);
		_context.Services.QueueRatingThrows(new InvalidOperationException("queue is down"));

		await Should.ThrowAsync<InvalidOperationException>(
			() => _handler.Handle(new ClearOwnerRatingCommand(game.Id.Value), CancellationToken.None));

		game.OwnerValues.Rating.ShouldBe(8m);
		game.PendingRatingRequestId.ShouldBeNull();
	}
}