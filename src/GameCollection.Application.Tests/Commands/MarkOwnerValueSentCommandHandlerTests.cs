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

public sealed class MarkOwnerValueSentCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly MarkOwnerValueSentCommandHandler _handler;

	public MarkOwnerValueSentCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<MarkOwnerValueSentCommandHandler>();
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task Handle_RequestHoldsTheMark_DropsItAndStoresTheGame()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(8m, null, [], null), pendingRatingRequestId: requestId);
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new MarkOwnerValueSentCommand(game.Id.Value, requestId, OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeTrue();
		game.PendingRatingRequestId.ShouldBeNull();
		game.OwnerValues.Rating.ShouldBe(8m);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(game, It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "192UC6")]
	public async Task Handle_NewerRequestHoldsTheMark_ReturnsFalseAndStoresNothing()
	{
		var newer = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: newer);
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new MarkOwnerValueSentCommand(game.Id.Value, Guid.NewGuid(), OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeFalse();
		game.PendingRatingRequestId.ShouldBe(newer);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task Handle_UnknownGame_ReturnsFalse()
	{
		var result = await _handler.Handle(new MarkOwnerValueSentCommand(Guid.NewGuid(), Guid.NewGuid(), OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeFalse();
	}
}