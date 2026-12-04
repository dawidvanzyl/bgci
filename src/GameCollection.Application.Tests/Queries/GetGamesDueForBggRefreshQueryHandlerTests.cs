using GameCollection.Application.Queries;
using GameCollection.Testing;
using GameCollection.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests.Queries;

public sealed class GetGamesDueForBggRefreshQueryHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private static readonly DateTime _now = new(2026, 12, 3, 4, 30, 0, DateTimeKind.Utc);

	private readonly GameCollectionTestContext _context;
	private readonly GetGamesDueForBggRefreshQueryHandler _handler;

	public GetGamesDueForBggRefreshQueryHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<GetGamesDueForBggRefreshQueryHandler>();
	}

	[Fact]
	[Trait("AC", "142UC6")]
	public async Task Handle_StoredGames_ReturnsTheDueBggGamesStalestFirst()
	{
		var older = CollectedGameFactory.CreateStoredBgg(bggId: 1, lastRefreshedAt: _now.AddDays(-40));
		var never = CollectedGameFactory.CreateStoredBgg(bggId: 2);
		var newer = CollectedGameFactory.CreateStoredBgg(bggId: 3, lastRefreshedAt: _now.AddDays(-35));
		var fresh = CollectedGameFactory.CreateStoredBgg(bggId: 4, lastRefreshedAt: _now.AddDays(-1));
		_context.Repositories.HasCollection(newer, fresh, CollectedGameFactory.CreateManual(), older, never);

		var due = await _handler.Handle(new GetGamesDueForBggRefreshQuery(_now), TestContext.Current.CancellationToken);

		due.Select(c => c.BggId).ShouldBe([2, 1, 3]);
		due.Select(c => c.GameId).ShouldBe([never.Id.Value, older.Id.Value, newer.Id.Value]);
	}
}