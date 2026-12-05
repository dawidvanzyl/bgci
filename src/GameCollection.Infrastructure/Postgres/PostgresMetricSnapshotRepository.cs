using Dapper;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using GameCollection.Infrastructure.Models;
using Npgsql;
using System.Data;

namespace GameCollection.Infrastructure.Postgres;

public sealed class PostgresMetricSnapshotRepository : IMetricSnapshotRepository
{
	private readonly string _connectionString;

	public PostgresMetricSnapshotRepository(string connectionString)
	{
		_connectionString = connectionString;
	}

	public async Task AddAsync(IReadOnlyCollection<MetricSnapshot> snapshots, CancellationToken cancellationToken = default)
	{
		if (snapshots.Count == 0)
		{
			return;
		}

		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_game_ids", snapshots.Select(s => s.GameId.Value).ToArray());
		parameters.Add("p_taken_at", snapshots.Select(s => s.TakenAt).ToArray());
		parameters.Add("p_bgg_ratings", snapshots.Select(s => s.Metrics.Rating?.Value).ToArray());
		parameters.Add("p_bgg_weights", snapshots.Select(s => s.Metrics.Weight?.Value).ToArray());
		parameters.Add("p_bgg_rating_counts", snapshots.Select(s => s.Metrics.RatingCount?.Value).ToArray());
		parameters.Add("p_bgg_ranks", snapshots.Select(s => s.Metrics.Rank?.Value).ToArray());
		await connection.ExecuteAsync(Call("add_metric_snapshots", parameters, cancellationToken));
	}

	public async Task<IReadOnlyList<MetricSnapshot>> GetByGameIdAsync(GameId gameId, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_game_id", gameId.Value);
		var rows = await connection.QueryAsync<MetricSnapshotRow>(Call("get_metric_snapshots", parameters, cancellationToken));
		return rows.Select(row => MapToDomain(gameId, row)).ToList().AsReadOnly();
	}

	private static CommandDefinition Call(string function, DynamicParameters parameters, CancellationToken cancellationToken) =>
		new(function, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);

	private static MetricSnapshot MapToDomain(GameId gameId, MetricSnapshotRow row) =>
		new(
			gameId,
			row.TakenAt,
			new BggMetrics(
				row.BggRating.HasValue ? new BggRating(row.BggRating.Value) : null,
				row.BggWeight.HasValue ? new BggWeight(row.BggWeight.Value) : null,
				row.BggRatingCount.HasValue ? new BggRatingCount(row.BggRatingCount.Value) : null,
				row.BggRank.HasValue ? new BggRank(row.BggRank.Value) : null));
}