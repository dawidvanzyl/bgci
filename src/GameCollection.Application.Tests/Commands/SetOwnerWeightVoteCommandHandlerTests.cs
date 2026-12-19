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

public sealed class SetOwnerWeightVoteCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly SetOwnerWeightVoteCommandHandler _handler;

	public SetOwnerWeightVoteCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<SetOwnerWeightVoteCommandHandler>();
	}

	[Theory]
	[Trait("AC", "194UC1")]
	[InlineData(1)]
	[InlineData(3)]
	[InlineData(5)]
	public async Task Handle_LevelFromOneToFive_IsAccepted(int level)
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await _handler.Handle(new SetOwnerWeightVoteCommand(game.Id.Value, level), CancellationToken.None);

		game.OwnerValues.WeightVote.ShouldBe(level);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task Handle_BggGame_StoresTheVoteWithAPendingMarkThenQueuesTheSameRequest()
	{
		var game = CollectedGameFactory.CreateStoredBgg(bggId: 230802, ownerValues: new OwnerValues(7.25m, 2, [], null));
		_context.Repositories.HasStored(game);
		Guid? storedMark = null;
		int? storedVote = null;
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()))
			.Callback((CollectedGame g, CancellationToken _) =>
			{
				storedMark = g.PendingWeightRequestId;
				storedVote = g.OwnerValues.WeightVote;
			});

		await _handler.Handle(new SetOwnerWeightVoteCommand(game.Id.Value, 4), CancellationToken.None);

		storedVote.ShouldBe(4);
		storedMark.ShouldNotBeNull();
		game.WeightKnownOnBgg.ShouldBe(2);
		game.OwnerValues.Rating.ShouldBe(7.25m);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueWeightVoteAsync(storedMark!.Value, game.Id.Value, 230802, 4, It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Theory]
	[Trait("AC", "194UC2")]
	[InlineData(0.0)]
	[InlineData(6.0)]
	[InlineData(2.5)]
	[InlineData(-1.0)]
	[InlineData(null)]
	public async Task Handle_VoteNotAllowed_ThrowsAndStoresAndQueuesNothing(double? vote)
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<InvalidOwnerWeightVoteException>(
			() => _handler.Handle(new SetOwnerWeightVoteCommand(game.Id.Value, (decimal?)vote), CancellationToken.None));

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.GetByIdAsync(It.IsAny<GameId>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueWeightVoteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "194UC2")]
	public async Task Handle_VoteTooLargeForAnInteger_ThrowsTheRefusal()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<InvalidOwnerWeightVoteException>(
			() => _handler.Handle(new SetOwnerWeightVoteCommand(game.Id.Value, 99999999999m), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "194UC2")]
	public async Task Handle_GameAddedByHand_ThrowsAndQueuesNothing()
	{
		var game = CollectedGameFactory.CreateManual();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<OwnerValueNeedsBggGameException>(
			() => _handler.Handle(new SetOwnerWeightVoteCommand(game.Id.Value, 3), CancellationToken.None));

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueWeightVoteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task Handle_UnknownGame_ThrowsNotFound()
	{
		await Should.ThrowAsync<KeyNotFoundException>(
			() => _handler.Handle(new SetOwnerWeightVoteCommand(Guid.NewGuid(), 3), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task Handle_QueueFails_RestoresTheOldVoteKnownValueAndMarkAsWholeNumbersAndLeavesTheRating()
	{
		var older = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(7.25m, 2, [], null),
			pendingWeightRequestId: older,
			weightSendState: OwnerValueSendState.Failed,
			weightKnownOnBgg: 1);
		_context.Repositories.HasStored(game);
		_context.Services.QueueWeightVoteThrows(new InvalidOperationException("queue is down"));
		var stored = new List<(int? Vote, Guid? Mark)>();
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()))
			.Callback((CollectedGame g, CancellationToken _) => stored.Add((g.OwnerValues.WeightVote, g.PendingWeightRequestId)));

		await Should.ThrowAsync<InvalidOperationException>(
			() => _handler.Handle(new SetOwnerWeightVoteCommand(game.Id.Value, 5), CancellationToken.None));

		stored.Count.ShouldBe(2);
		stored[0].Vote.ShouldBe(5);
		stored[0].Mark.ShouldNotBe(older);
		stored[1].ShouldBe((2, older));
		game.WeightSendState.ShouldBe(OwnerValueSendState.Failed);
		game.WeightKnownOnBgg.ShouldBe(1);
		game.OwnerValues.Rating.ShouldBe(7.25m);
	}

	[Fact]
	[Trait("AC", "194UC3")]
	public async Task Handle_QueueFailsAndTheCallerCancelled_StillStoresTheRestore()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, 2, [], null));
		_context.Repositories.HasStored(game);
		_context.Services.QueueWeightVoteThrows(new InvalidOperationException("queue is down"));
		using var source = new CancellationTokenSource();

		await Should.ThrowAsync<InvalidOperationException>(
			() => _handler.Handle(new SetOwnerWeightVoteCommand(game.Id.Value, 5), source.Token));

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(game, CancellationToken.None),
			Times.Once);
		game.OwnerValues.WeightVote.ShouldBe(2);
		game.PendingWeightRequestId.ShouldBeNull();
	}
}
