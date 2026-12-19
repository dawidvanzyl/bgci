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

public sealed class SetOwnerRatingCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly SetOwnerRatingCommandHandler _handler;

	public SetOwnerRatingCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<SetOwnerRatingCommandHandler>();
	}

	[Fact]
	[Trait("AC", "192UC3")]
	public async Task Handle_BggGame_StoresTheRatingWithAPendingMarkThenQueuesTheSameRequest()
	{
		var game = CollectedGameFactory.CreateStoredBgg(bggId: 230802);
		_context.Repositories.HasStored(game);
		Guid? storedMark = null;
		decimal? storedRating = null;
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()))
			.Callback((CollectedGame g, CancellationToken _) =>
			{
				storedMark = g.PendingRatingRequestId;
				storedRating = g.OwnerValues.Rating;
			});

		await _handler.Handle(new SetOwnerRatingCommand(game.Id.Value, 8.5m), CancellationToken.None);

		storedRating.ShouldBe(8.5m);
		storedMark.ShouldNotBeNull();
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueRatingAsync(storedMark!.Value, game.Id.Value, 230802, CollectedGameFactory.DefaultBggCollId, 8.5m, It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Theory]
	[Trait("AC", "192UC2")]
	[InlineData(7.3)]
	[InlineData(0.0)]
	[InlineData(11.0)]
	[InlineData(null)]
	public async Task Handle_RatingNotAllowed_ThrowsAndReadsStoresAndQueuesNothing(double? rating)
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<InvalidOwnerRatingException>(
			() => _handler.Handle(new SetOwnerRatingCommand(game.Id.Value, (decimal?)rating), CancellationToken.None));

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueRatingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<long?>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "192UC4")]
	public async Task Handle_GameAddedByHand_ThrowsAndQueuesNothing()
	{
		var game = CollectedGameFactory.CreateManual();
		_context.Repositories.HasStored(game);

		await Should.ThrowAsync<OwnerValueNeedsBggGameException>(
			() => _handler.Handle(new SetOwnerRatingCommand(game.Id.Value, 8m), CancellationToken.None));

		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
		_context.Services.BggWriteQueueMock.Verify(
			q => q.QueueRatingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<long?>(), It.IsAny<decimal?>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "192UC3")]
	public async Task Handle_UnknownGame_ThrowsNotFound()
	{
		await Should.ThrowAsync<KeyNotFoundException>(
			() => _handler.Handle(new SetOwnerRatingCommand(Guid.NewGuid(), 8m), CancellationToken.None));
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task Handle_QueueFails_RestoresTheOldRatingAndMarkAndRethrows()
	{
		var older = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(6m, 2, [], null), pendingRatingRequestId: older);
		_context.Repositories.HasStored(game);
		_context.Services.QueueRatingThrows(new InvalidOperationException("queue is down"));
		var stored = new List<(decimal? Rating, Guid? Mark)>();
		_context.Repositories.CollectedGameRepositoryMock
			.Setup(r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()))
			.Callback((CollectedGame g, CancellationToken _) => stored.Add((g.OwnerValues.Rating, g.PendingRatingRequestId)));

		await Should.ThrowAsync<InvalidOperationException>(
			() => _handler.Handle(new SetOwnerRatingCommand(game.Id.Value, 9m), CancellationToken.None));

		stored.Count.ShouldBe(2);
		stored[0].Rating.ShouldBe(9m);
		stored[0].Mark.ShouldNotBe(older);
		stored[1].ShouldBe((6m, older));
		game.OwnerValues.WeightVote.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task Handle_QueueFails_OldRequestsJobStillMarksTheGameSent()
	{
		var older = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: older);
		_context.Repositories.HasStored(game);
		_context.Services.QueueRatingThrows(new InvalidOperationException("queue is down"));
		await Should.ThrowAsync<InvalidOperationException>(
			() => _handler.Handle(new SetOwnerRatingCommand(game.Id.Value, 9m), CancellationToken.None));

		var marked = _context.ServiceProvider.GetRequiredService<MarkOwnerValueSentCommandHandler>();
		var result = await marked.Handle(new MarkOwnerValueSentCommand(game.Id.Value, older, OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeTrue();
		game.PendingRatingRequestId.ShouldBeNull();
	}
}