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

public sealed class MarkOwnerValueStateCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;

	public MarkOwnerValueStateCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
	}

	[Fact]
	[Trait("AC", "193UC2")]
	public async Task MarkFailed_RequestHoldsTheMark_StoresTheFailedStateAndKeepsTheRating()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(ownerValues: new OwnerValues(8m, null, [], null), pendingRatingRequestId: requestId);
		_context.Repositories.HasStored(game);
		var handler = _context.ServiceProvider.GetRequiredService<MarkOwnerValueFailedCommandHandler>();

		var result = await handler.Handle(new MarkOwnerValueFailedCommand(game.Id.Value, requestId, OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeTrue();
		game.RatingSendState.ShouldBe(OwnerValueSendState.Failed);
		game.OwnerValues.Rating.ShouldBe(8m);
		_context.Repositories.CollectedGameRepositoryMock.Verify(r => r.UpdateOwnerValuesAsync(game, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task MarkWaiting_RequestHoldsTheMark_StoresTheWaitingState()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId);
		_context.Repositories.HasStored(game);
		var handler = _context.ServiceProvider.GetRequiredService<MarkOwnerValueWaitingCommandHandler>();

		var result = await handler.Handle(new MarkOwnerValueWaitingCommand(game.Id.Value, requestId, OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeTrue();
		game.RatingSendState.ShouldBe(OwnerValueSendState.WaitingForBgg);
	}

	[Fact]
	[Trait("AC", "193UC4")]
	public async Task MarkPending_WaitingGame_StoresThePendingState()
	{
		var requestId = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: requestId, ratingSendState: OwnerValueSendState.WaitingForBgg);
		_context.Repositories.HasStored(game);
		var handler = _context.ServiceProvider.GetRequiredService<MarkOwnerValuePendingCommandHandler>();

		var result = await handler.Handle(new MarkOwnerValuePendingCommand(game.Id.Value, requestId, OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeTrue();
		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
	}

	[Fact]
	[Trait("AC", "193UC9")]
	public async Task MarkFailed_NewerRequestHoldsTheMark_StoresNothing()
	{
		var newer = Guid.NewGuid();
		var game = CollectedGameFactory.CreateStoredBgg(pendingRatingRequestId: newer);
		_context.Repositories.HasStored(game);
		var handler = _context.ServiceProvider.GetRequiredService<MarkOwnerValueFailedCommandHandler>();

		var result = await handler.Handle(new MarkOwnerValueFailedCommand(game.Id.Value, Guid.NewGuid(), OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeFalse();
		game.RatingSendState.ShouldBe(OwnerValueSendState.Pending);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateOwnerValuesAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "193UC9")]
	public async Task MarkWaiting_UnknownGame_ReturnsFalse()
	{
		var handler = _context.ServiceProvider.GetRequiredService<MarkOwnerValueWaitingCommandHandler>();

		var result = await handler.Handle(new MarkOwnerValueWaitingCommand(Guid.NewGuid(), Guid.NewGuid(), OwnerValueSendKind.Rating), CancellationToken.None);

		result.ShouldBeFalse();
	}
}