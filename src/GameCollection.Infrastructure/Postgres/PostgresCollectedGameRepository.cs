using Dapper;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using GameCollection.Infrastructure.Models;
using Npgsql;
using System.Data;

namespace GameCollection.Infrastructure.Postgres;

public sealed class PostgresCollectedGameRepository : ICollectedGameRepository
{
	private readonly string _connectionString;

	public PostgresCollectedGameRepository(string connectionString)
	{
		_connectionString = connectionString;
	}

	public async Task<CollectedGame?> GetByIdAsync(GameId id, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", id.Value);
		var row = await connection.QuerySingleOrDefaultAsync<GameRow>(Call("get_collected_game_by_id", parameters, cancellationToken));
		return row is null ? null : MapToDomain(row);
	}

	public async Task<IReadOnlyList<CollectedGame>> GetAllAsync(CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var rows = await connection.QueryAsync<GameRow>(Call("get_collected_games", null, cancellationToken));
		return rows.Select(MapToDomain).ToList().AsReadOnly();
	}

	public async Task<IReadOnlyList<CollectedGame>> GetByIdsAsync(IReadOnlyCollection<GameId> ids, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_ids", ids.Select(id => id.Value).ToArray());
		var rows = await connection.QueryAsync<GameRow>(Call("get_collected_games_by_ids", parameters, cancellationToken));
		return rows.Select(MapToDomain).ToList().AsReadOnly();
	}

	public async Task AddAsync(CollectedGame game, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = GameParameters(game);
		parameters.Add("p_added_at", game.AddedAt);
		parameters.Add("p_bgg_status", ToText(game.BggStatus));
		parameters.Add("p_updated_at", game.UpdatedAt);
		parameters.Add("p_bgg_rating_count", game.BggRatingCount?.Value);
		parameters.Add("p_bgg_rank", game.BggRank?.Value);
		parameters.Add("p_bgg_best_player_counts", game.BggBestPlayerCounts.ToArray());
		parameters.Add("p_bgg_community_age", game.BggCommunityAge);
		await connection.ExecuteAsync(Call("create_collected_game", parameters, cancellationToken));
	}

	public async Task UpdateAsync(CollectedGame game, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = GameParameters(game);
		parameters.Add("p_updated_at", game.UpdatedAt);
		await connection.ExecuteAsync(Call("update_collected_game", parameters, cancellationToken));
	}

	public async Task UpdateBggStatusAsync(CollectedGame game, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", game.Id.Value);
		parameters.Add("p_bgg_status", ToText(game.BggStatus));
		parameters.Add("p_bgg_coll_id", game.BggCollId);
		await connection.ExecuteAsync(Call("update_collected_game_bgg_status", parameters, cancellationToken));
	}

	public async Task UpdateRefreshedAsync(CollectedGame game, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", game.Id.Value);
		parameters.Add("p_description", game.Description);
		parameters.Add("p_play_time_minutes", game.PlayTime?.Minutes);
		parameters.Add("p_min_play_time", game.MinPlayTimeMinutes);
		parameters.Add("p_max_play_time", game.MaxPlayTimeMinutes);
		parameters.Add("p_bgg_rating", game.BggRating?.Value);
		parameters.Add("p_bgg_weight", game.BggWeight?.Value);
		parameters.Add("p_min_age", game.MinAge);
		parameters.Add("p_best_player_count_min", game.BestPlayerCountMin);
		parameters.Add("p_best_player_count_max", game.BestPlayerCountMax);
		parameters.Add("p_categories", game.Categories.ToArray());
		parameters.Add("p_mechanics", game.Mechanics.ToArray());
		parameters.Add("p_updated_at", game.UpdatedAt);
		parameters.Add("p_last_changed_at", game.LastChangedAt);
		parameters.Add("p_last_refreshed_at", game.LastRefreshedAt);
		parameters.Add("p_bgg_rating_count", game.BggRatingCount?.Value);
		parameters.Add("p_bgg_rank", game.BggRank?.Value);
		parameters.Add("p_bgg_best_player_counts", game.BggBestPlayerCounts.ToArray());
		parameters.Add("p_bgg_community_age", game.BggCommunityAge);
		await connection.ExecuteAsync(Call("update_collected_game_refresh", parameters, cancellationToken));
	}

	public async Task MarkRefreshedAsync(IReadOnlyCollection<GameId> ids, DateTime refreshedAt, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_ids", ids.Select(id => id.Value).ToArray());
		parameters.Add("p_refreshed_at", refreshedAt);
		await connection.ExecuteAsync(Call("mark_collected_games_refreshed", parameters, cancellationToken));
	}

	public async Task UpdateOwnerValuesAsync(CollectedGame game, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", game.Id.Value);
		parameters.Add("p_owner_rating", game.OwnerValues.Rating);
		parameters.Add("p_owner_weight_vote", game.OwnerValues.WeightVote);
		parameters.Add("p_owner_best_player_counts", game.OwnerValues.BestPlayerCounts.ToArray());
		parameters.Add("p_owner_age_vote", game.OwnerValues.AgeVote);
		parameters.Add("p_imported_owner_rating", game.ImportedOwnerValues.Rating);
		parameters.Add("p_imported_owner_weight_vote", game.ImportedOwnerValues.WeightVote);
		parameters.Add("p_imported_owner_best_player_counts", game.ImportedOwnerValues.BestPlayerCounts.ToArray());
		parameters.Add("p_imported_owner_age_vote", game.ImportedOwnerValues.AgeVote);
		parameters.Add("p_owner_values_imported_at", game.OwnerValuesImportedAt);
		parameters.Add("p_pending_rating_request_id", game.PendingRatingRequestId);
		parameters.Add("p_rating_send_state", game.RatingSendState is { } sendState ? SendStateText(sendState) : null);
		parameters.Add("p_rating_known_on_bgg", game.RatingKnownOnBgg);
		parameters.Add("p_pending_weight_request_id", game.PendingWeightRequestId);
		parameters.Add("p_weight_send_state", game.WeightSendState is { } weightState ? SendStateText(weightState) : null);
		parameters.Add("p_weight_known_on_bgg", game.WeightKnownOnBgg);
		parameters.Add("p_pending_age_request_id", game.PendingAgeRequestId);
		parameters.Add("p_age_send_state", game.AgeSendState is { } ageState ? SendStateText(ageState) : null);
		parameters.Add("p_age_known_on_bgg", game.AgeKnownOnBgg);
		await connection.ExecuteAsync(Call("update_collected_game_owner_values", parameters, cancellationToken));
	}

	public async Task DeleteAsync(GameId id, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", id.Value);
		await connection.ExecuteAsync(Call("delete_collected_game", parameters, cancellationToken));
	}

	private static CommandDefinition Call(string function, DynamicParameters? parameters, CancellationToken cancellationToken) =>
		new(function, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);

	private static DynamicParameters GameParameters(CollectedGame game)
	{
		var parameters = new DynamicParameters();
		parameters.Add("p_id", game.Id.Value);
		parameters.Add("p_name", game.Name.Value);
		parameters.Add("p_year", game.Year);
		parameters.Add("p_description", game.Description);
		parameters.Add("p_min_players", game.PlayerCount?.Min);
		parameters.Add("p_max_players", game.PlayerCount?.Max);
		parameters.Add("p_play_time_minutes", game.PlayTime?.Minutes);
		parameters.Add("p_min_play_time", game.MinPlayTimeMinutes);
		parameters.Add("p_max_play_time", game.MaxPlayTimeMinutes);
		parameters.Add("p_bgg_rating", game.BggRating?.Value);
		parameters.Add("p_bgg_weight", game.BggWeight?.Value);
		parameters.Add("p_min_age", game.MinAge);
		parameters.Add("p_best_player_count_min", game.BestPlayerCountMin);
		parameters.Add("p_best_player_count_max", game.BestPlayerCountMax);
		parameters.Add("p_cover_image_url", game.CoverImageUrl?.ToString());
		parameters.Add("p_categories", game.Categories.ToArray());
		parameters.Add("p_mechanics", game.Mechanics.ToArray());
		parameters.Add("p_designers", game.Designers.ToArray());
		parameters.Add("p_artists", game.Artists.ToArray());
		parameters.Add("p_publishers", game.Publishers.ToArray());
		parameters.Add("p_subdomains", game.Subdomains.ToArray());
		parameters.Add("p_bgg_id", game.BggId?.Value);
		parameters.Add("p_bgg_coll_id", game.BggCollId);
		parameters.Add("p_parent_game_id", game.ParentGameId?.Value);
		return parameters;
	}

	private static string? ToText(BggStatus? status) => status switch
	{
		null => null,
		BggStatus.Pending => "pending",
		BggStatus.Sent => "sent",
		BggStatus.Failed => "failed",
		_ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
	};

	private static BggStatus ParseStatus(string status) => status switch
	{
		"pending" => BggStatus.Pending,
		"sent" => BggStatus.Sent,
		"failed" => BggStatus.Failed,
		_ => throw new InvalidOperationException($"Unknown BGG status '{status}'.")
	};

	private static string SendStateText(OwnerValueSendState state) => state switch
	{
		OwnerValueSendState.Pending => "pending",
		OwnerValueSendState.WaitingForBgg => "waiting",
		OwnerValueSendState.Failed => "failed",
		_ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
	};

	private static OwnerValueSendState ParseSendState(string state) => state switch
	{
		"pending" => OwnerValueSendState.Pending,
		"waiting" => OwnerValueSendState.WaitingForBgg,
		"failed" => OwnerValueSendState.Failed,
		_ => throw new InvalidOperationException($"Unknown send state '{state}'.")
	};

	private static CollectedGame MapToDomain(GameRow row)
	{
		var game = CollectedGame.Reconstitute(
			id: GameId.From(row.Id),
			name: new GameName(row.Name),
			year: row.Year,
			description: row.Description,
			playerCount: row.MinPlayers.HasValue && row.MaxPlayers.HasValue
				? new PlayerCount(row.MinPlayers.Value, row.MaxPlayers.Value)
				: null,
			playTime: row.PlayTimeMinutes.HasValue
				? new PlayTime(row.PlayTimeMinutes.Value)
				: null,
			minPlayTimeMinutes: row.MinPlayTime,
			maxPlayTimeMinutes: row.MaxPlayTime,
			bggRating: row.BggRating.HasValue
				? new BggRating(row.BggRating.Value)
				: null,
			bggWeight: row.BggWeight.HasValue
				? new BggWeight(row.BggWeight.Value)
				: null,
			minAge: row.MinAge,
			bestPlayerCountMin: row.BestPlayerCountMin,
			bestPlayerCountMax: row.BestPlayerCountMax,
			coverImageUrl: row.CoverImageUrl is not null
				? new Uri(row.CoverImageUrl)
				: null,
			categories: row.Categories,
			mechanics: row.Mechanics,
			designers: row.Designers,
			artists: row.Artists,
			publishers: row.Publishers,
			subdomains: row.Subdomains,
			bggId: row.BggId.HasValue
				? BggGameId.From(row.BggId.Value)
				: null,
			bggCollId: row.BggCollId,
			bggStatus: row.BggStatus is null ? null : ParseStatus(row.BggStatus),
			parentGameId: row.ParentGameId.HasValue
				? GameId.From(row.ParentGameId.Value)
				: null,
			addedAt: row.AddedAt,
			updatedAt: row.UpdatedAt,
			lastRefreshedAt: row.LastRefreshedAt,
			lastChangedAt: row.LastChangedAt,
			bggRatingCount: row.BggRatingCount.HasValue
				? new BggRatingCount(row.BggRatingCount.Value)
				: null,
			bggRank: row.BggRank.HasValue
				? new BggRank(row.BggRank.Value)
				: null,
			bggBestPlayerCounts: row.BggBestPlayerCounts,
			bggCommunityAge: row.BggCommunityAge,
			ownerValues: new OwnerValues(row.OwnerRating, row.OwnerWeightVote, row.OwnerBestPlayerCounts, row.OwnerAgeVote),
			importedOwnerValues: new OwnerValues(row.ImportedOwnerRating, row.ImportedOwnerWeightVote, row.ImportedOwnerBestPlayerCounts, row.ImportedOwnerAgeVote),
			ownerValuesImportedAt: row.OwnerValuesImportedAt,
			pendingRatingRequestId: row.PendingRatingRequestId,
			ratingSendState: row.RatingSendState is null ? null : ParseSendState(row.RatingSendState),
			ratingKnownOnBgg: row.RatingKnownOnBgg,
			pendingWeightRequestId: row.PendingWeightRequestId,
			weightSendState: row.WeightSendState is null ? null : ParseSendState(row.WeightSendState),
			weightKnownOnBgg: row.WeightKnownOnBgg,
			pendingAgeRequestId: row.PendingAgeRequestId,
			ageSendState: row.AgeSendState is null ? null : ParseSendState(row.AgeSendState),
			ageKnownOnBgg: row.AgeKnownOnBgg
		);

		game.SetExpansionCount(row.ExpansionCount);
		return game;
	}
}