using GameCollection.Application.Commands;
using GameCollection.Domain.Aggregates;
using GameCollection.Testing;
using GameCollection.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests.Commands;

public sealed class UpdateGameCommandHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly UpdateGameCommandHandler _handler;

	public UpdateGameCommandHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<UpdateGameCommandHandler>();
	}

	[Fact]
	[Trait("AC", "142UC12")]
	public async Task Handle_GameFromBgg_IsRefusedAndLeftUnchanged()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		_context.Repositories.HasStored(game);

		var refusal = await Should.ThrowAsync<BggGameReadOnlyException>(
			() => _handler.Handle(UpdateGameCommandFactory.Create(game.Id.Value), TestContext.Current.CancellationToken));

		refusal.GameId.ShouldBe(game.Id.Value);
		game.Name.Value.ShouldBe("Catan");
		game.PlayTime!.Minutes.ShouldBe(90);
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateAsync(It.IsAny<CollectedGame>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "142UC12")]
	public async Task Handle_GameAddedByHand_IsUpdated()
	{
		var game = CollectedGameFactory.CreateManual();
		_context.Repositories.HasStored(game);

		await _handler.Handle(UpdateGameCommandFactory.Create(game.Id.Value), TestContext.Current.CancellationToken);

		game.Name.Value.ShouldBe("Catan Edited");
		_context.Repositories.CollectedGameRepositoryMock.Verify(
			r => r.UpdateAsync(game, It.IsAny<CancellationToken>()),
			Times.Once);
	}
}