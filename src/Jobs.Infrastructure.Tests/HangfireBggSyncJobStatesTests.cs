using BggIntegration.Application.Models;
using GameCollection.Testing.Postgres;
using Hangfire;
using Hangfire.Common;
using Hangfire.PostgreSql;
using Hangfire.PostgreSql.Factories;
using Hangfire.States;
using Jobs.Infrastructure.Postgres;
using Npgsql;
using Shouldly;
using Xunit;

namespace Jobs.Infrastructure.Tests;

public sealed class HangfireBggSyncJobStatesTests
{
	private readonly PostgresContainerFixture _postgres;

	public HangfireBggSyncJobStatesTests(PostgresContainerFixture postgres)
	{
		_postgres = postgres;
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task GetActiveAsync_SyncJobOnItsWayThroughTheQueue_IsQueuedThenRunningThenGone()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		await using var connection = new NpgsqlConnection(database.ConnectionString);
		await connection.OpenAsync(TestContext.Current.CancellationToken);
		var storage = Storage(connection);
		var client = new BackgroundJobClient(storage);
		var states = new HangfireBggSyncJobStates(storage);

		(await ActiveAsync(states)).ShouldBeNull();

		await new HangfireBggSyncQueue(client).QueueManualSyncAsync(TestContext.Current.CancellationToken);
		(await ActiveAsync(states)).ShouldBe(new BggSyncActiveJob(BggSyncRunState.Queued, BggSyncTrigger.Manual, null));

		using var storageConnection = storage.GetConnection();
		using var fetched = storageConnection.FetchNextJob([BggQueue.Name], TestContext.Current.CancellationToken);
		(await ActiveAsync(states)).ShouldBe(new BggSyncActiveJob(BggSyncRunState.Queued, BggSyncTrigger.Manual, null));

		client.ChangeState(fetched.JobId, new StartedProcessingState(DateTime.UtcNow));
		var running = (await ActiveAsync(states)).ShouldNotBeNull();
		running.State.ShouldBe(BggSyncRunState.Running);
		running.StartedAt.ShouldNotBeNull().ShouldBe(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));

		client.ChangeState(fetched.JobId, new SucceededState(null, 0, 0));
		fetched.RemoveFromQueue();
		(await ActiveAsync(states)).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task GetActiveAsync_FetchedJobThatNowWaitsForARetry_IsNotActive()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		await using var connection = new NpgsqlConnection(database.ConnectionString);
		await connection.OpenAsync(TestContext.Current.CancellationToken);
		var storage = Storage(connection);
		var client = new BackgroundJobClient(storage);
		await new HangfireBggSyncQueue(client).QueueManualSyncAsync(TestContext.Current.CancellationToken);
		using var storageConnection = storage.GetConnection();
		using var fetched = storageConnection.FetchNextJob([BggQueue.Name], TestContext.Current.CancellationToken);

		client.ChangeState(fetched.JobId, new ScheduledState(TimeSpan.FromHours(1)));

		(await ActiveAsync(new HangfireBggSyncJobStates(storage))).ShouldBeNull();
	}

	// Hangfire's own ProcessingState has no public constructor
	private sealed class StartedProcessingState(DateTime startedAt) : IState
	{
		public string Name => ProcessingState.StateName;

		public string? Reason => null;

		public bool IsFinal => false;

		public bool IgnoreJobLoadException => false;

		public Dictionary<string, string> SerializeData() => new()
		{
			["StartedAt"] = JobHelper.SerializeDateTime(startedAt),
			["ServerId"] = "server",
			["WorkerId"] = "worker"
		};
	}

	private static Task<BggSyncActiveJob?> ActiveAsync(HangfireBggSyncJobStates states) =>
		states.GetActiveAsync(TestContext.Current.CancellationToken);

	private static PostgreSqlStorage Storage(NpgsqlConnection connection)
	{
		var options = new PostgreSqlStorageOptions { PrepareSchemaIfNecessary = false, SchemaName = "hangfire" };
		return new PostgreSqlStorage(new ExistingNpgsqlConnectionFactory(connection, options), options);
	}
}