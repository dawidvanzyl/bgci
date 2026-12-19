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

public sealed class SetOwnerAgeVoteCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly SetOwnerAgeVoteCommandHandler _handler;

	public SetOwnerAgeVoteCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<SetOwnerAgeVoteCommandHandler>();
	}

	[Theory]
	[Trait("AC", "195UC1")]
	[InlineData(2)]
	[InlineData(8)]
	[InlineData(21)]
	public async Task Handle_AgeBggAllows_IsAccepted(int age)
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await _handler.Handle(new SetOwnerAgeVoteCommand(game.Id.Value, age), CancellationToken.None);

		game.OwnerValues.AgeVote.ShouldBe(age);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task Handle_BggGame_StoresTheVoteWithAPendingMarkThenQueuesTheSameRequest()
	{
		var game = CollectedGameFactory.CreateStoredBgg(bggId: 230802, ownerValues: new OwnerValues(7.25m, 2, [], 8));
		_context.Repositories.HasStored(game);
		Guid? storedMark = null;
		int? storedVote = null;
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()))
			.Callback((CollectedGame g, CancellationToken _) =>
			{
				storedMark = g.PendingAgeRequestId;
				storedVote = g.OwnerValues.AgeVote;
			});

		await _handler.Handle(new SetOwnerAgeVoteCommand(game.Id.Value, 12), CancellationToken.None);

		storedVote.ShouldBe(12);
		storedMark.ShouldNotBeNull();
		game.AgeKnownOnBgg.ShouldBe(8);
		game.OwnerValues.Rating.ShouldBe(7.25m);
		game.OwnerValues.WeightVote.ShouldBe(2);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueAgeVoteAsync(storedMark!.Value, game.Id.Value, 230802, 12, It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Theory]
	[Trait("AC", "195UC2")]
	[InlineData(7.0)]
	[InlineData(0.0)]
	[InlineData(22.0)]
	[InlineData(10.5)]
	[InlineData(null)]
	public async Task Handle_AgeNotAllowed_ThrowsAndStoresAndQueuesNothing(double? age)
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<InvalidOwnerAgeVoteException>(
			() => _handler.Handle(new SetOwnerAgeVoteCommand(game.Id.Value, (decimal?)age), CancellationToken.None));

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.GetByIdAsync(It.IsAny<GameId>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueAgeVoteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "195UC2")]
	public async Task Handle_AgeTooLargeForAnInteger_ThrowsTheRefusal()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<InvalidOwnerAgeVoteException>(
			() => _handler.Handle(new SetOwnerAgeVoteCommand(game.Id.Value, 99999999999m), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "195UC2")]
	public async Task Handle_GameAddedByHand_ThrowsAndQueuesNothing()
	{
		var game = CollectedGameFactory.CreateManual();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<OwnerValueNeedsBggGameException>(
			() => _handler.Handle(new SetOwnerAgeVoteCommand(game.Id.Value, 10), CancellationToken.None));

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueAgeVoteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task Handle_UnknownGame_ThrowsNotFound()
	{
		await Should.ThrowAsync<KeyNotFoundException>(
			() => _handler.Handle(new SetOwnerAgeVoteCommand(Guid.NewGuid(), 10), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task Handle_QueueFails_RestoresTheOldVoteKnownValueAndMarkAndLeavesTheWeightVote()
	{
		var older = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(
			ownerValues: new OwnerValues(null, 2, [], 10),
			pendingAgeRequestId: older,
			ageSendState: OwnerValueSendState.Failed,
			ageKnownOnBgg: 6);
		_context.Repositories.HasStored(game);
		_context.Services.QueueAgeVoteThrows(new InvalidOperationException("queue is down"));
		var stored = new List<(int? Vote, Guid? Mark)>();
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()))
			.Callback((CollectedGame g, CancellationToken _) => stored.Add((g.OwnerValues.AgeVote, g.PendingAgeRequestId)));

		await Should.ThrowAsync<InvalidOperationException>(
			() => _handler.Handle(new SetOwnerAgeVoteCommand(game.Id.Value, 14), CancellationToken.None));

		stored.Count.ShouldBe(2);
		stored[0].Vote.ShouldBe(14);
		stored[0].Mark.ShouldNotBe(older);
		stored[1].ShouldBe((10, older));
		game.AgeSendState.ShouldBe(OwnerValueSendState.Failed);
		game.AgeKnownOnBgg.ShouldBe(6);
		game.OwnerValues.WeightVote.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task Handle_QueueFailsAndTheCallerCancelled_StillStoresTheRestore()
	{
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(null, null, [], 8));
		_context.Repositories.HasStored(game);
		_context.Services.QueueAgeVoteThrows(new InvalidOperationException("queue is down"));
		using var source = new CancellationTokenSource();

		await Should.ThrowAsync<InvalidOperationException>(
			() => _handler.Handle(new SetOwnerAgeVoteCommand(game.Id.Value, 14), source.Token));

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(game, CancellationToken.None),
			Times.Once);
		game.OwnerValues.AgeVote.ShouldBe(8);
		game.PendingAgeRequestId.ShouldBeNull();
	}
}
