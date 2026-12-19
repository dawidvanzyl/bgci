using Dapper;
using GameCollection.Testing.Postgres;
using Hangfire.PostgreSql;
using Hangfire.PostgreSql.Factories;
using Jobs.Infrastructure.Postgres;
using Npgsql;
using Shared.Persistence.Migrations;

namespace Jobs.Infrastructure.Tests;

internal sealed class JobsTestDatabase
{
	private JobsTestDatabase(string connectionString)
	{
		ConnectionString = connectionString;
		Repository = new PostgresBggWriteRequestRepository(connectionString);
	}

	public string ConnectionString { get; }

	public PostgresBggWriteRequestRepository Repository { get; }

	public static async Task<JobsTestDatabase> CreateAsync(PostgresContainerFixture postgres)
	{
		var connectionString = await postgres.CreateDatabaseAsync();
		InstallHangfireSchema(connectionString);
		var scripts = MigrationScripts.LoadEmbedded(typeof(DependencyInjection).Assembly, "Jobs.Infrastructure.Postgres.Scripts.");
		await new DatabaseMigrationRunner(connectionString, scripts).RunAsync();
		return new JobsTestDatabase(connectionString);
	}

	public Task InsertHangfireJobAsync(long id, string stateName) =>
		ExecuteAsync(
			$$"""
			insert into hangfire.job (id, invocationdata, arguments, createdat, statename)
			overriding system value
			values ({{id}}, '{}'::jsonb, '[]'::jsonb, now(), '{{stateName}}')
			""");

	public Task SetHangfireJobStateAsync(long id, string stateName) =>
		ExecuteAsync($"update hangfire.job set statename = '{stateName}' where id = {id}");

	public Task DeleteHangfireJobAsync(long id) =>
		ExecuteAsync($"delete from hangfire.job where id = {id}");

	private static void InstallHangfireSchema(string connectionString)
	{
		var options = new PostgreSqlStorageOptions { PrepareSchemaIfNecessary = true };
		using var connection = new NpgsqlConnection(connectionString);
		connection.Open();
		_ = new PostgreSqlStorage(new ExistingNpgsqlConnectionFactory(connection, options), options);
	}

	public async Task ExecuteAsync(string sql)
	{
		await using var connection = new NpgsqlConnection(ConnectionString);
		await connection.OpenAsync();
		await using var command = new NpgsqlCommand(sql, connection);
		await command.ExecuteNonQueryAsync();
	}

	public async Task<IReadOnlyList<RequestRow>> RequestsAsync()
	{
		await using var connection = new NpgsqlConnection(ConnectionString);
		var rows = await connection.QueryAsync<RequestRow>(new CommandDefinition(
			"""
			select id, kind, bgg_id as BggId, game_id as GameId, name, collection_item_id as CollectionItemId, account,
				idempotency_key as IdempotencyKey, status, job_id as JobId, attempts, rating, weight_vote::integer as WeightVote,
				age_vote::integer as AgeVote, kept_maximum_age::integer as KeptMaximumAge, maximum_age_read_at as MaximumAgeReadAt
			from bgg_write_requests
			order by created_at
			"""));
		return rows.ToList();
	}

	public async Task<IReadOnlyList<LogRow>> LogAsync()
	{
		await using var connection = new NpgsqlConnection(ConnectionString);
		var rows = await connection.QueryAsync<LogRow>(new CommandDefinition(
			"""
			select request_id as RequestId, job_type as JobType, account, cast(payload as text) as Payload, result, error, attempts,
				started_at as StartedAt, ended_at as EndedAt
			from bgg_job_log
			order by id
			"""));
		return rows.ToList();
	}

	public sealed record RequestRow(
		Guid Id,
		string Kind,
		int BggId,
		Guid? GameId,
		string Name,
		long? CollectionItemId,
		string Account,
		string IdempotencyKey,
		string Status,
		string? JobId,
		int Attempts,
		decimal? Rating,
		int? WeightVote,
		int? AgeVote = null,
		int? KeptMaximumAge = null,
		DateTime? MaximumAgeReadAt = null);

	public sealed record LogRow(
		Guid? RequestId,
		string JobType,
		string Account,
		string Payload,
		string? Result,
		string? Error,
		int Attempts,
		DateTime StartedAt,
		DateTime EndedAt);
}