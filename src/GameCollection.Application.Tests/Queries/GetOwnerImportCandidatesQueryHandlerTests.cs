using GameCollection.Application.Queries;
using GameCollection.Domain.ValueObjects;
using GameCollection.Testing;
using GameCollection.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests.Queries;

public sealed class GetOwnerImportCandidatesQueryHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private static readonly DateTime _now = new(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

	private readonly GameCollectionTestContext _context;
	private readonly GetOwnerImportCandidatesQueryHandler _handler;

	public GetOwnerImportCandidatesQueryHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<GetOwnerImportCandidatesQueryHandler>();
	}

	[Fact]
	[Trait("AC", "191UC9")]
	public async Task Handle_NoGameId_ReturnsTheDueGamesWithTheirCollectionItemIds()
	{
		var never = CollectedGameFactory.CreateStoredBgg(bggId: 7, lastRefreshedAt: _now);
		_context.Repositories.HasCollection(never);

		var result = await _handler.Handle(new GetOwnerImportCandidatesQuery(_now), CancellationToken.None);

		var candidate = result.ShouldHaveSingleItem();
		candidate.GameId.ShouldBe(never.Id.Value);
		candidate.BggId.ShouldBe(7);
		candidate.BggCollId.ShouldBe(CollectedGameFactory.DefaultBggCollId);
	}

	[Fact]
	[Trait("AC", "191UC10")]
	public async Task Handle_GameAddedByHand_ReturnsNothing()
	{
		_context.Repositories.HasCollection(CollectedGameFactory.CreateManual());

		var result = await _handler.Handle(new GetOwnerImportCandidatesQuery(_now), CancellationToken.None);

		result.ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "191UC9")]
	public async Task Handle_OneSentGame_ReturnsOnlyThatGame()
	{
		var game = CollectedGameFactory.CreateStoredBgg(lastRefreshedAt: _now, ownerValuesImportedAt: _now);
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new GetOwnerImportCandidatesQuery(_now, game.Id.Value), CancellationToken.None);

		result.ShouldHaveSingleItem().GameId.ShouldBe(game.Id.Value);
	}

	[Fact]
	[Trait("AC", "191UC10")]
	public async Task Handle_OneGameThatIsNotSent_ReturnsNothing()
	{
		var game = CollectedGameFactory.CreateFromBgg(bggCollId: null, bggStatus: BggStatus.Pending);
		_context.Repositories.HasStored(game);

		var result = await _handler.Handle(new GetOwnerImportCandidatesQuery(_now, game.Id.Value), CancellationToken.None);

		result.ShouldBeEmpty();
	}
}
