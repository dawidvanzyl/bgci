using GameCollection.Application.Queries;
using GameCollection.Domain.ValueObjects;
using GameCollection.Testing;
using GameCollection.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace GameCollection.Application.Tests.Queries;

public sealed class GetGameHistoryQueryHandlerTests : IClassFixture<GameCollectionTestFixture>
{
	private readonly GameCollectionTestContext _context;
	private readonly GetGameHistoryQueryHandler _handler;

	public GetGameHistoryQueryHandlerTests(GameCollectionTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<GetGameHistoryQueryHandler>();
	}

	[Fact]
	[Trait("AC", "144UC4")]
	public async Task Handle_SeveralSnapshots_ReturnsEverySnapshotNewestFirst()
	{
		var game = CollectedGameFactory.CreateStoredBgg();
		var oldest = MetricSnapshotFactory.Create(game.Id, new DateTime(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc), rank: null);
		var middle = MetricSnapshotFactory.Create(game.Id, new DateTime(2026, 10, 1, 12, 0, 0, DateTimeKind.Utc), rank: 60);
		var newest = MetricSnapshotFactory.Create(game.Id, new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc), rank: 57);
		_context.Repositories.HasHistory(game, middle, newest, oldest);

		var history = await _handler.Handle(new GetGameHistoryQuery(game.Id.Value), TestContext.Current.CancellationToken);

		history.ShouldBe([newest.ToDto(), middle.ToDto(), oldest.ToDto()]);
	}

	[Fact]
	[Trait("AC", "144UC5")]
	public async Task Handle_UnknownGame_ThrowsNotFound()
	{
		await Should.ThrowAsync<KeyNotFoundException>(
			() => _handler.Handle(new GetGameHistoryQuery(GameId.New().Value), TestContext.Current.CancellationToken));
	}
}