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

public sealed class ClearOwnerWeightVoteCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly ClearOwnerWeightVoteCommandHandler _handler;

	public ClearOwnerWeightVoteCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<ClearOwnerWeightVoteCommandHandler>();
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_GameWithAVote_StoresNoVoteWithAPendingMarkAndQueuesANullVote()
	{
		var game = CollectedGameFactory.CreateStoredBgg(bggId: 230802, ownerValues: new OwnerValues(8m, 2, [], null));
		_context.Repositories.HasStored(game);

		await _handler.Handle(new ClearOwnerWeightVoteCommand(game.Id.Value), CancellationToken.None);

		game.OwnerValues.WeightVote.ShouldBeNull();
		game.OwnerValues.Rating.ShouldBe(8m);
		game.PendingWeightRequestId.ShouldNotBeNull();
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(game, It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueWeightVoteAsync(game.PendingWeightRequestId!.Value, game.Id.Value, 230802, null, It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_GameWithNoVoteAndNothingPending_QueuesNothing()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await _handler.Handle(new ClearOwnerWeightVoteCommand(game.Id.Value), CancellationToken.None);

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueWeightVoteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_GameAddedByHand_Throws()
	{
		var game = CollectedGameFactory.CreateManual();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<OwnerValueNeedsBggGameException>(
			() => _handler.Handle(new ClearOwnerWeightVoteCommand(game.Id.Value), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_UnknownGame_ThrowsNotFound()
	{
		await Should.ThrowAsync<KeyNotFoundException>(
			() => _handler.Handle(new ClearOwnerWeightVoteCommand(Guid.NewGuid()), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task Handle_QueueFails_RestoresTheOldVoteAndMarkAndRethrows()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 3, [], null));
		_context.Repositories.HasStored(game);
		_context.Services.QueueWeightVoteThrows(new InvalidOperationException("queue is down"));

		await Should.ThrowAsync<InvalidOperationException>(
			() => _handler.Handle(new ClearOwnerWeightVoteCommand(game.Id.Value), CancellationToken.None));

		game.OwnerValues.WeightVote.ShouldBe(3);
		game.PendingWeightRequestId.ShouldBeNull();
	}
}
