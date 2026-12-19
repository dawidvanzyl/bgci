using BggIntegration.Application.Abstractions;
using BggIntegration.Application.Commands;
using BggIntegration.Application.Models;
using Dapper;
using Jobs.Application.Abstractions;
using Jobs.Application.LiveTest;
using Jobs.Application.Models;
using Jobs.Infrastructure.Models;
using Npgsql;
using System.Data;
using System.Text.Json;

namespace Jobs.Infrastructure.Postgres;

public sealed class PostgresBggWriteRequestRepository : IBggWriteRequestRepository, IBggLiveTestLog, IBggSyncRunLog, IBggRefreshRunLog, IBggRunErrorLog, IBggWriteRequestReset
{
	private static readonly JsonSerializerOptions _payloadOptions = new(JsonSerializerDefaults.Web);

	private readonly string _connectionString;

	public PostgresBggWriteRequestRepository(string connectionString)
	{
		_connectionString = connectionString;
	}

	public async Task<bool> CreateAsync(
		Guid id,
		BggWriteKind kind,
		int bggId,
		Guid? gameId,
		string name,
		long? collectionItemId,
		string account,
		string idempotencyKey,
		DateTimeOffset createdAt,
		decimal? rating,
		int? weightVote,
		int? ageVote,
		CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", id);
		parameters.Add("p_kind", ToText(kind));
		parameters.Add("p_bgg_id", bggId);
		parameters.Add("p_game_id", gameId);
		parameters.Add("p_name", name);
		parameters.Add("p_collection_item_id", collectionItemId);
		parameters.Add("p_account", account);
		parameters.Add("p_idempotency_key", idempotencyKey);
		parameters.Add("p_created_at", createdAt);
		parameters.Add("p_rating", rating);
		parameters.Add("p_weight_vote", weightVote);
		parameters.Add("p_age_vote", ageVote);
		return await connection.ExecuteScalarAsync<bool>(Call("create_bgg_write_request", parameters, cancellationToken));
	}

	public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", id);
		await connection.ExecuteAsync(Call("delete_bgg_write_request", parameters, cancellationToken));
	}

	public async Task SetJobAsync(Guid id, string jobId, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", id);
		parameters.Add("p_job_id", jobId);
		await connection.ExecuteAsync(Call("set_bgg_write_request_job", parameters, cancellationToken));
	}

	public async Task<BggWriteRequest?> GetAsync(Guid requestId, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", requestId);
		var row = await connection.QuerySingleOrDefaultAsync<BggWriteRequestRow>(
			Call("get_bgg_write_request", parameters, cancellationToken));
		return row is null ? null : MapToModel(row);
	}

	public async Task<IReadOnlyList<int>> GetPendingRemoveBggIdsAsync(string account, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_account", account);
		var ids = await connection.QueryAsync<int>(Call("get_pending_bgg_remove_bgg_ids", parameters, cancellationToken));
		return ids.ToList();
	}

	public async Task<int?> StartAttemptAsync(Guid requestId, DateTimeOffset at, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", requestId);
		parameters.Add("p_at", at);
		return await connection.ExecuteScalarAsync<int?>(Call("start_bgg_write_attempt", parameters, cancellationToken));
	}

	public async Task<bool> HasUnfinishedEarlierRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", requestId);
		return await connection.ExecuteScalarAsync<bool>(Call("has_unfinished_earlier_bgg_write_request", parameters, cancellationToken));
	}

	public async Task<bool> HasUnresolvedRemoveAsync(string account, int bggId, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_account", account);
		parameters.Add("p_bgg_id", bggId);
		return await connection.ExecuteScalarAsync<bool>(Call("has_unresolved_bgg_remove", parameters, cancellationToken));
	}

	public async Task<int?> CancelUnfinishedAddAsync(
		Guid gameId,
		string account,
		string jobType,
		DateTimeOffset at,
		CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_game_id", gameId);
		parameters.Add("p_account", account);
		parameters.Add("p_job_type", jobType);
		parameters.Add("p_at", at);
		return await connection.ExecuteScalarAsync<int?>(Call("cancel_unfinished_bgg_add", parameters, cancellationToken));
	}

	public async Task<(bool Read, int? KeptMaximumAge)> CarryKeptMaximumAgeAsync(Guid requestId, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_request_id", requestId);
		var row = await connection.QuerySingleAsync<KeptMaximumAgeRow>(Call("carry_bgg_kept_maximum_age", parameters, cancellationToken));
		return (row.MaximumAgeRead, row.KeptMaximumAge);
	}

	public async Task<int?> RecordKeptMaximumAgeAsync(Guid requestId, int? maximumAge, DateTimeOffset at, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_request_id", requestId);
		parameters.Add("p_maximum_age", maximumAge);
		parameters.Add("p_at", at);
		return await connection.ExecuteScalarAsync<int?>(Call("record_bgg_kept_maximum_age", parameters, cancellationToken));
	}

	public async Task CompleteAsync(BggWriteCompletion completion, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", completion.RequestId);
		parameters.Add("p_status", ToText(completion.Status));
		parameters.Add("p_collection_item_id", completion.CollectionItemId);
		parameters.Add("p_job_type", completion.JobType);
		parameters.Add("p_account", completion.Account);
		parameters.Add("p_payload", completion.Payload);
		parameters.Add("p_result", completion.Result);
		parameters.Add("p_error", completion.Error);
		parameters.Add("p_attempts", completion.Attempts);
		parameters.Add("p_started_at", completion.StartedAt);
		parameters.Add("p_ended_at", completion.EndedAt);
		await connection.ExecuteAsync(Call("complete_bgg_write_request", parameters, cancellationToken));
	}

	public async Task LogAttemptAsync(BggWriteCompletion attempt, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", attempt.RequestId);
		parameters.Add("p_job_type", attempt.JobType);
		parameters.Add("p_account", attempt.Account);
		parameters.Add("p_payload", attempt.Payload);
		parameters.Add("p_result", attempt.Result);
		parameters.Add("p_error", attempt.Error);
		parameters.Add("p_attempts", attempt.Attempts);
		parameters.Add("p_started_at", attempt.StartedAt);
		parameters.Add("p_ended_at", attempt.EndedAt);
		await connection.ExecuteAsync(Call("log_bgg_write_attempt", parameters, cancellationToken));
	}

	public async Task<int> CancelOlderUnsentAsync(Guid requestId, string jobType, DateTimeOffset at, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_request_id", requestId);
		parameters.Add("p_job_type", jobType);
		parameters.Add("p_at", at);
		return await connection.ExecuteScalarAsync<int>(Call("cancel_older_unsent_bgg_owner_value", parameters, cancellationToken));
	}

	public async Task<string?> CancelUnsentAsync(Guid requestId, string account, string jobType, DateTimeOffset at, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", requestId);
		parameters.Add("p_account", account);
		parameters.Add("p_job_type", jobType);
		parameters.Add("p_at", at);
		return await connection.ExecuteScalarAsync<string?>(Call("cancel_unsent_bgg_write_request", parameters, cancellationToken));
	}

	public async Task<string?> ReopenAsync(Guid requestId, string account, string jobType, DateTimeOffset at, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", requestId);
		parameters.Add("p_account", account);
		parameters.Add("p_job_type", jobType);
		parameters.Add("p_at", at);
		return await connection.ExecuteScalarAsync<string?>(Call("reopen_bgg_write_request", parameters, cancellationToken));
	}

	public async Task<string?> GetErrorAsync(Guid requestId, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", requestId);
		return await connection.ExecuteScalarAsync<string?>(Call("get_bgg_write_request_error", parameters, cancellationToken));
	}

	public async Task<bool> CancelAsync(Guid requestId, string jobType, DateTimeOffset at, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_id", requestId);
		parameters.Add("p_job_type", jobType);
		parameters.Add("p_at", at);
		return await connection.ExecuteScalarAsync<bool>(Call("cancel_bgg_write_request", parameters, cancellationToken));
	}

	public async Task RecordAsync(BggLiveTestRecord record, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_job_type", record.JobType);
		parameters.Add("p_account", record.Account);
		parameters.Add("p_payload", record.Payload);
		parameters.Add("p_result", record.Result);
		parameters.Add("p_error", record.Error);
		parameters.Add("p_started_at", record.StartedAt);
		parameters.Add("p_ended_at", record.EndedAt);
		await connection.ExecuteAsync(Call("record_bgg_live_test_run", parameters, cancellationToken));
	}

	public async Task RecordAsync(BggSyncRunRecord record, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var payload = new BggSyncRunPayload(ToText(record.Trigger), record.Added, record.Removed, record.FailedBggIds, ToText(record.Failure));
		var parameters = new DynamicParameters();
		parameters.Add("p_job_type", record.JobType);
		parameters.Add("p_account", record.Account);
		parameters.Add("p_payload", JsonSerializer.Serialize(payload, _payloadOptions));
		parameters.Add("p_result", ToText(record.Result));
		parameters.Add("p_error", record.Error);
		parameters.Add("p_started_at", record.StartedAt);
		parameters.Add("p_ended_at", record.EndedAt);
		await connection.ExecuteAsync(Call("record_bgg_sync_run", parameters, cancellationToken));
	}

	public async Task RecordAsync(BggRefreshRunRecord record, CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var payload = new BggRefreshRunPayload(record.Refreshed, record.Changed, record.FailedBggIds.Count, record.FailedBggIds, ToText(record.Failure));
		var parameters = new DynamicParameters();
		parameters.Add("p_job_type", record.JobType);
		parameters.Add("p_account", record.Account);
		parameters.Add("p_payload", JsonSerializer.Serialize(payload, _payloadOptions));
		parameters.Add("p_result", ToText(record.Result));
		parameters.Add("p_error", record.Error);
		parameters.Add("p_started_at", record.StartedAt);
		parameters.Add("p_ended_at", record.EndedAt);
		await connection.ExecuteAsync(Call("record_bgg_sync_run", parameters, cancellationToken));
	}

	public async Task<BggSyncRunRecord?> GetLatestAsync(CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_job_type", RunBggSyncCommandHandler.JobType);
		var row = await connection.QuerySingleOrDefaultAsync<BggSyncRunRow>(
			Call("get_latest_bgg_sync_run", parameters, cancellationToken));
		return row is null ? null : MapToModel(row);
	}

	async Task<BggRefreshRunRecord?> IBggRefreshRunLog.GetLatestAsync(CancellationToken cancellationToken)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_job_type", RunBggRefreshCommandHandler.JobType);
		var row = await connection.QuerySingleOrDefaultAsync<BggSyncRunRow>(
			Call("get_latest_bgg_sync_run", parameters, cancellationToken));
		return row is null ? null : MapToRefreshModel(row);
	}

	public async Task<IReadOnlyList<BggRunErrorRecord>> GetErrorsAsync(CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		var parameters = new DynamicParameters();
		parameters.Add("p_sync_job_type", RunBggSyncCommandHandler.JobType);
		parameters.Add("p_refresh_job_type", RunBggRefreshCommandHandler.JobType);
		var rows = await connection.QueryAsync<BggRunRow>(Call("get_bgg_run_errors", parameters, cancellationToken));
		return rows.Select(MapToError).ToList();
	}

	public async Task ResetAsync(CancellationToken cancellationToken = default)
	{
		await using var connection = new NpgsqlConnection(_connectionString);
		await connection.ExecuteAsync(Call("reset_bgg_jobs", null, cancellationToken));
	}

	private static CommandDefinition Call(string function, DynamicParameters? parameters, CancellationToken cancellationToken) =>
		new(function, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);

	private static string ToText(BggWriteKind kind) => kind switch
	{
		BggWriteKind.Add => "add",
		BggWriteKind.Remove => "remove",
		BggWriteKind.Rating => "rating",
		BggWriteKind.Weight => "weight",
		BggWriteKind.Age => "age",
		_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
	};

	private static string ToText(BggWriteRequestStatus status) => status switch
	{
		BggWriteRequestStatus.Queued => "queued",
		BggWriteRequestStatus.Sent => "sent",
		BggWriteRequestStatus.Failed => "failed",
		BggWriteRequestStatus.Cancelled => "cancelled",
		_ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
	};

	private static string ToText(BggSyncTrigger trigger) => trigger switch
	{
		BggSyncTrigger.Manual => "manual",
		BggSyncTrigger.Scheduled => "scheduled",
		_ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger, null)
	};

	private static string ToText(BggSyncRunResult result) => result switch
	{
		BggSyncRunResult.Succeeded => "succeeded",
		BggSyncRunResult.Failed => "failed",
		BggSyncRunResult.Stopped => "stopped",
		_ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
	};

	private static string? ToText(BggRunFailure? failure) => failure switch
	{
		null => null,
		BggRunFailure.BggUnavailable => "bggUnavailable",
		BggRunFailure.JobsServiceStopped => "jobsServiceStopped",
		BggRunFailure.CollectionRead => "collectionRead",
		BggRunFailure.Save => "save",
		_ => throw new ArgumentOutOfRangeException(nameof(failure), failure, null)
	};

	private static BggRunFailure? ParseFailure(string? failure) => failure switch
	{
		null => null,
		"bggUnavailable" => BggRunFailure.BggUnavailable,
		"jobsServiceStopped" => BggRunFailure.JobsServiceStopped,
		"collectionRead" => BggRunFailure.CollectionRead,
		"save" => BggRunFailure.Save,
		_ => throw new InvalidOperationException($"Unknown BGG run failure '{failure}'.")
	};

	private static BggSyncTrigger ParseTrigger(string trigger) => trigger switch
	{
		"manual" => BggSyncTrigger.Manual,
		"scheduled" => BggSyncTrigger.Scheduled,
		_ => throw new InvalidOperationException($"Unknown BGG sync trigger '{trigger}'.")
	};

	private static BggSyncRunResult ParseResult(string result) => result switch
	{
		"succeeded" => BggSyncRunResult.Succeeded,
		"failed" => BggSyncRunResult.Failed,
		"stopped" => BggSyncRunResult.Stopped,
		_ => throw new InvalidOperationException($"Unknown BGG run result '{result}'.")
	};

	private static TPayload ReadPayload<TPayload>(string payload) =>
		JsonSerializer.Deserialize<TPayload>(payload, _payloadOptions)
			?? throw new InvalidOperationException("A BGG run has an empty payload.");

	private static DateTimeOffset ToUtc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

	private static BggRunErrorRecord MapToError(BggRunRow row)
	{
		if (row.JobType == RunBggSyncCommandHandler.JobType)
		{
			var sync = ReadPayload<BggSyncRunPayload>(row.Payload);
			return new BggRunErrorRecord(
				BggRunJob.MembershipSync,
				ParseTrigger(sync.Trigger),
				ParseResult(row.Result),
				ParseFailure(sync.Failure),
				sync.FailedBggIds,
				ToUtc(row.EndedAt));
		}

		var refresh = ReadPayload<BggRefreshRunPayload>(row.Payload);
		return new BggRunErrorRecord(
			BggRunJob.Refresh,
			null,
			ParseResult(row.Result),
			ParseFailure(refresh.Failure),
			refresh.FailedBggIds,
			ToUtc(row.EndedAt));
	}

	private static BggRefreshRunRecord MapToRefreshModel(BggSyncRunRow row)
	{
		var payload = ReadPayload<BggRefreshRunPayload>(row.Payload);
		return new BggRefreshRunRecord(
			RunBggRefreshCommandHandler.JobType,
			RunBggRefreshCommandHandler.Account,
			payload.Refreshed,
			payload.Changed,
			payload.FailedBggIds,
			ParseResult(row.Result),
			row.Error,
			ToUtc(row.StartedAt),
			ToUtc(row.EndedAt),
			ParseFailure(payload.Failure));
	}

	private static BggSyncRunRecord MapToModel(BggSyncRunRow row)
	{
		var payload = ReadPayload<BggSyncRunPayload>(row.Payload);
		return new BggSyncRunRecord(
			RunBggSyncCommandHandler.JobType,
			RunBggSyncCommandHandler.Account,
			ParseTrigger(payload.Trigger),
			payload.Added,
			payload.Removed,
			payload.FailedBggIds,
			ParseResult(row.Result),
			row.Error,
			ToUtc(row.StartedAt),
			ToUtc(row.EndedAt),
			ParseFailure(payload.Failure));
	}

	private static BggWriteRequest MapToModel(BggWriteRequestRow row) =>
		new(
			row.Id,
			row.Kind switch
			{
				"add" => BggWriteKind.Add,
				"remove" => BggWriteKind.Remove,
				"rating" => BggWriteKind.Rating,
				"weight" => BggWriteKind.Weight,
				"age" => BggWriteKind.Age,
				_ => throw new InvalidOperationException($"Unknown BGG write kind '{row.Kind}'.")
			},
			row.BggId,
			row.GameId,
			row.Name,
			row.CollectionItemId,
			row.Account,
			row.Status switch
			{
				"queued" => BggWriteRequestStatus.Queued,
				"sent" => BggWriteRequestStatus.Sent,
				"failed" => BggWriteRequestStatus.Failed,
				"cancelled" => BggWriteRequestStatus.Cancelled,
				_ => throw new InvalidOperationException($"Unknown BGG write status '{row.Status}'.")
			},
			row.Attempts,
			row.Rating,
			row.WeightVote,
			row.AgeVote,
			row.KeptMaximumAge,
			row.MaximumAgeReadAt is not null);
}