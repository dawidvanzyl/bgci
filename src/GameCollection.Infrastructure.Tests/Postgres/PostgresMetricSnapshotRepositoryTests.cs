using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;
using GameCollection.Infrastructure.Postgres;
using GameCollection.Infrastructure.Tests.Postgres.Migrations;
using GameCollection.Testing.Factories;
using GameCollection.Testing.Postgres;
using Shared.Persistence.Migrations;
using Shouldly;
using Xunit;

namespace GameCollection.Infrastructure.Tests.Postgres;

public sealed class PostgresMetricSnapshotRepositoryTests
{
	private readonly PostgresContainerFixture _postgres;

	public PostgresMetricSnapshotRepositoryTests(PostgresContainerFixture postgres)
	{
		_postgres = postgres;
	}

	[Fact]
	[Trait("AC", "144UC1")]
	public async Task AddAsync_SnapshotsOfTwoGames_ReadsBackTheValuesOfEachWithNulls()
	{
		var (games, snapshots) = await NewRepositoriesAsync();
		var full = await StoredGameAsync(games, bggId: 13);
		var bare = await StoredGameAsync(games, bggId: 230802);
		var withValues = MetricSnapshotFactory.Create(full.Id, bggRating: 8.4m, bggWeight: 3.62m, ratingCount: 53100, rank: 498);
		var withNulls = MetricSnapshotFactory.Create(bare.Id, bggRating: null, bggWeight: null, ratingCount: null, rank: null);

		await snapshots.AddAsync([withValues, withNulls], TestContext.Current.CancellationToken);

		(await snapshots.GetByGameIdAsync(full.Id, TestContext.Current.CancellationToken)).ShouldBe([withValues]);
		(await snapshots.GetByGameIdAsync(bare.Id, TestContext.Current.CancellationToken)).ShouldBe([withNulls]);
	}

	[Fact]
	[Trait("AC", "144UC4")]
	public async Task GetByGameIdAsync_SeveralSnapshots_ReturnsNewestFirstAndTheLaterAddedFirstAtTheSameTime()
	{
		var (games, snapshots) = await NewRepositoriesAsync();
		var game = await StoredGameAsync(games, bggId: 13);
		var september = new DateTime(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc);
		var december = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
		var oldest = MetricSnapshotFactory.Create(game.Id, september, rank: 60);
		var firstOfDecember = MetricSnapshotFactory.Create(game.Id, december, rank: 58);
		var secondOfDecember = MetricSnapshotFactory.Create(game.Id, december, rank: 57);
		await snapshots.AddAsync([firstOfDecember], TestContext.Current.CancellationToken);
		await snapshots.AddAsync([oldest, secondOfDecember], TestContext.Current.CancellationToken);

		var history = await snapshots.GetByGameIdAsync(game.Id, TestContext.Current.CancellationToken);

		history.ShouldBe([secondOfDecember, firstOfDecember, oldest]);
	}

	[Fact]
	[Trait("AC", "183UC16")]
	public async Task AddAsync_OneGameOfTheBatchWasRemoved_StoresTheSnapshotsOfTheOthers()
	{
		var (games, snapshots) = await NewRepositoriesAsync();
		var kept = await StoredGameAsync(games, bggId: 13);
		var removed = await StoredGameAsync(games, bggId: 230802);
		await games.DeleteAsync(removed.Id, TestContext.Current.CancellationToken);
		var ofKept = MetricSnapshotFactory.Create(kept.Id);

		await snapshots.AddAsync([MetricSnapshotFactory.Create(removed.Id), ofKept], TestContext.Current.CancellationToken);

		(await snapshots.GetByGameIdAsync(kept.Id, TestContext.Current.CancellationToken)).ShouldBe([ofKept]);
		(await snapshots.GetByGameIdAsync(removed.Id, TestContext.Current.CancellationToken)).ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "183UC16")]
	public async Task AddAsync_NoSnapshots_StoresNothing()
	{
		var (games, snapshots) = await NewRepositoriesAsync();
		var game = await StoredGameAsync(games, bggId: 13);

		await snapshots.AddAsync([], TestContext.Current.CancellationToken);

		(await snapshots.GetByGameIdAsync(game.Id, TestContext.Current.CancellationToken)).ShouldBeEmpty();
	}

	private static async Task<CollectedGame> StoredGameAsync(PostgresCollectedGameRepository games, int bggId)
	{
		var game = CollectedGameFactory.CreateFromBgg(bggId: bggId);
		await games.AddAsync(game, TestContext.Current.CancellationToken);
		return game;
	}

	private async Task<(PostgresCollectedGameRepository Games, PostgresMetricSnapshotRepository Snapshots)> NewRepositoriesAsync()
	{
		var connectionString = await _postgres.CreateDatabaseAsync();
		await new DatabaseMigrationRunner(connectionString, EmbeddedMigrationScripts.Load()).RunAsync(TestContext.Current.CancellationToken);
		return (new PostgresCollectedGameRepository(connectionString), new PostgresMetricSnapshotRepository(connectionString));
	}
}