using BggIntegration.Application.Abstractions;
using BggIntegration.Application.Models;
using BggIntegration.Testing.Factories;
using GameCollection.Testing.Postgres;
using Jobs.Application.Models;
using Shouldly;
using System.Text.Json;
using Xunit;

namespace Jobs.Infrastructure.Tests;

public sealed class PostgresBggWriteRequestRepositoryTests
{
	private static readonly DateTimeOffset _createdAt = new(2026, 11, 24, 10, 0, 0, TimeSpan.Zero);

	private readonly PostgresContainerFixture _postgres;

	public PostgresBggWriteRequestRepositoryTests(PostgresContainerFixture postgres)
	{
		_postgres = postgres;
	}

	[Fact]
	[Trait("AC", "141UC6")]
	public async Task RecordAsync_SyncRun_WritesOneLogRowWithoutARequest()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var run = SyncRun(BggSyncRunResult.Stopped, "BGG was unavailable: No answer from BGG.");

		await database.Repository.RecordAsync(run, TestContext.Current.CancellationToken);

		var row = (await database.LogAsync()).ShouldHaveSingleItem();
		row.RequestId.ShouldBeNull();
		row.JobType.ShouldBe("BGG sync");
		row.Account.ShouldBe("owner");
		row.Result.ShouldBe("stopped");
		row.Error.ShouldBe(run.Error);
		row.Attempts.ShouldBe(1);
		row.StartedAt.ShouldBe(run.StartedAt.UtcDateTime);
		row.EndedAt.ShouldBe(run.EndedAt.UtcDateTime);
		using var payload = JsonDocument.Parse(row.Payload);
		payload.RootElement.GetProperty("trigger").GetString().ShouldBe("scheduled");
		payload.RootElement.GetProperty("added").GetInt32().ShouldBe(2);
		payload.RootElement.GetProperty("removed").GetInt32().ShouldBe(1);
		payload.RootElement.GetProperty("failedBggIds").EnumerateArray().Select(id => id.GetInt32()).ShouldBe([13, 3179]);
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task GetLatestAsync_SeveralRows_ReturnsTheNewestSyncRun()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		await database.Repository.RecordAsync(SyncRun(BggSyncRunResult.Failed, "older"), TestContext.Current.CancellationToken);
		var newest = SyncRun(BggSyncRunResult.Succeeded, null);
		await database.Repository.RecordAsync(newest, TestContext.Current.CancellationToken);
		await database.Repository.RecordAsync(
			SyncRun(BggSyncRunResult.Failed, "other job") with { JobType = "BGG live test" },
			TestContext.Current.CancellationToken);

		var latest = await database.Repository.GetLatestAsync(TestContext.Current.CancellationToken);

		latest.ShouldNotBeNull();
		latest.FailedBggIds.ShouldBe(newest.FailedBggIds);
		(latest with { FailedBggIds = newest.FailedBggIds }).ShouldBe(newest);
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task GetLatestAsync_NoSyncRun_ReturnsNull()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		(await database.Repository.GetLatestAsync(TestContext.Current.CancellationToken)).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "142UC11")]
	public async Task RecordAsync_RefreshRun_WritesOneLogRowWithItsCounts()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var run = BggRefreshRunRecordFactory.Create(refreshed: 4, changed: 2, failedBggIds: [13, 3179]);

		await database.Repository.RecordAsync(run, TestContext.Current.CancellationToken);

		var row = (await database.LogAsync()).ShouldHaveSingleItem();
		row.RequestId.ShouldBeNull();
		row.JobType.ShouldBe("BGG refresh");
		row.Account.ShouldBe("owner");
		row.Result.ShouldBe("succeeded");
		row.Error.ShouldBeNull();
		row.StartedAt.ShouldBe(run.StartedAt.UtcDateTime);
		row.EndedAt.ShouldBe(run.EndedAt.UtcDateTime);
		using var payload = JsonDocument.Parse(row.Payload);
		payload.RootElement.GetProperty("refreshed").GetInt32().ShouldBe(4);
		payload.RootElement.GetProperty("changed").GetInt32().ShouldBe(2);
		payload.RootElement.GetProperty("failed").GetInt32().ShouldBe(2);
		payload.RootElement.GetProperty("failedBggIds").EnumerateArray().Select(id => id.GetInt32()).ShouldBe([13, 3179]);
	}

	[Fact]
	[Trait("AC", "145UC2")]
	public async Task GetLatestAsync_SeveralRows_ReturnsTheNewestRefreshRun()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		IBggRefreshRunLog log = database.Repository;
		await log.RecordAsync(BggRefreshRunRecordFactory.Create(changed: 9), cancellationToken);
		var newest = BggRefreshRunRecordFactory.Create(
			refreshed: 4, changed: 2, failedBggIds: [13, 3179], result: BggSyncRunResult.Failed, error: "raw", failure: BggRunFailure.Save);
		await log.RecordAsync(newest, cancellationToken);
		await database.Repository.RecordAsync(SyncRun(BggSyncRunResult.Succeeded, null), cancellationToken);

		var latest = await log.GetLatestAsync(cancellationToken);

		latest.ShouldNotBeNull();
		latest.FailedBggIds.ShouldBe(newest.FailedBggIds);
		(latest with { FailedBggIds = newest.FailedBggIds }).ShouldBe(newest);
	}

	[Fact]
	[Trait("AC", "145UC2")]
	public async Task GetLatestAsync_NoRefreshRun_ReturnsNull()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		IBggRefreshRunLog log = database.Repository;

		(await log.GetLatestAsync(TestContext.Current.CancellationToken)).ShouldBeNull();
	}

	[Theory]
	[InlineData(null)]
	[InlineData(BggRunFailure.BggUnavailable)]
	[InlineData(BggRunFailure.JobsServiceStopped)]
	[InlineData(BggRunFailure.CollectionRead)]
	[InlineData(BggRunFailure.Save)]
	[Trait("AC", "145UC4")]
	public async Task RecordAsync_SyncRunWithAFailureKind_ReadsTheSameKindBack(BggRunFailure? failure)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		await database.Repository.RecordAsync(SyncRun(BggSyncRunResult.Failed, "raw") with { Failure = failure }, cancellationToken);

		var latest = await database.Repository.GetLatestAsync(cancellationToken);
		var errors = await database.Repository.GetErrorsAsync(cancellationToken);

		latest.ShouldNotBeNull().Failure.ShouldBe(failure);
		errors.ShouldHaveSingleItem().Failure.ShouldBe(failure);
	}

	[Fact]
	[Trait("AC", "145UC4")]
	public async Task GetLatestAsync_PayloadWithoutAFailureKind_ReadsNone()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		await database.ExecuteAsync(
			"""
			insert into bgg_job_log (job_type, account, payload, result, attempts, started_at, ended_at)
			values ('BGG sync', 'owner', '{"trigger":"manual","added":0,"removed":0,"failedBggIds":[]}', 'stopped', 1, now(), now())
			""");

		var latest = await database.Repository.GetLatestAsync(TestContext.Current.CancellationToken);

		latest.ShouldNotBeNull().Failure.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "145UC4")]
	public async Task GetErrorsAsync_MixedRows_ReturnsOnlyTheRunsThatDidNotGoWellNewestFirst()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		IBggRefreshRunLog refreshLog = database.Repository;
		BggSyncRunRecord Sync(int minute, BggSyncRunResult result, BggSyncTrigger trigger) =>
			SyncRun(result, null) with { Trigger = trigger, EndedAt = _createdAt.AddMinutes(minute) };
		BggRefreshRunRecord Refresh(int minute, BggSyncRunResult result, params int[] failedBggIds) =>
			BggRefreshRunRecordFactory.Create(failedBggIds: failedBggIds, result: result) with { EndedAt = _createdAt.AddMinutes(minute) };

		await refreshLog.RecordAsync(Refresh(6, BggSyncRunResult.Succeeded, 230802), cancellationToken);
		await database.Repository.RecordAsync(Sync(1, BggSyncRunResult.Failed, BggSyncTrigger.Manual), cancellationToken);
		await database.Repository.RecordAsync(Sync(2, BggSyncRunResult.Succeeded, BggSyncTrigger.Scheduled), cancellationToken);
		await database.Repository.RecordAsync(Sync(3, BggSyncRunResult.Stopped, BggSyncTrigger.Scheduled), cancellationToken);
		await refreshLog.RecordAsync(Refresh(4, BggSyncRunResult.Succeeded), cancellationToken);
		await refreshLog.RecordAsync(Refresh(5, BggSyncRunResult.Stopped), cancellationToken);
		await refreshLog.RecordAsync(Refresh(0, BggSyncRunResult.Failed), cancellationToken);
		await database.Repository.RecordAsync(
			Sync(7, BggSyncRunResult.Failed, BggSyncTrigger.Manual) with { JobType = "BGG live test" },
			cancellationToken);
		await CompleteAsync(database, await CreatedRequestAsync(database), BggWriteRequestStatus.Failed);

		var errors = await database.Repository.GetErrorsAsync(cancellationToken);

		errors.Select(e => (e.Job, e.Trigger, e.Result, (int)(e.EndedAt - _createdAt).TotalMinutes)).ShouldBe(
		[
			(BggRunJob.Refresh, null, BggSyncRunResult.Succeeded, 6),
			(BggRunJob.Refresh, null, BggSyncRunResult.Stopped, 5),
			(BggRunJob.MembershipSync, BggSyncTrigger.Scheduled, BggSyncRunResult.Stopped, 3),
			(BggRunJob.MembershipSync, BggSyncTrigger.Manual, BggSyncRunResult.Failed, 1),
			(BggRunJob.Refresh, null, BggSyncRunResult.Failed, 0)
		]);
		errors[0].FailedBggIds.ShouldBe([230802]);
	}

	private static async Task<Guid> CreatedRequestAsync(JobsTestDatabase database)
	{
		var id = Guid.NewGuid();
		await CreateAsync(database, id);
		return id;
	}

	private static BggSyncRunRecord SyncRun(BggSyncRunResult result, string? error) =>
		new("BGG sync", "owner", BggSyncTrigger.Scheduled, 2, 1, [13, 3179], result, error, _createdAt, _createdAt.AddSeconds(9));

	[Fact]
	[Trait("AC", "111UC5")]
	public async Task CreateAsync_SecondRequestWithTheSameKey_InsertsNothingAndReportsFalse()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();

		var first = await CreateAsync(database, gameId: gameId);
		var second = await CreateAsync(database, gameId: gameId);

		first.ShouldBeTrue();
		second.ShouldBeFalse();
		(await database.RequestsAsync()).ShouldHaveSingleItem();
	}

	[Fact]
	[Trait("AC", "183UC20")]
	public async Task GetAsync_StoredRequest_ReturnsEveryValue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		var gameId = Guid.NewGuid();
		await CreateAsync(database, id, gameId, BggWriteKind.Remove, collectionItemId: 777);

		var request = await database.Repository.GetAsync(id, TestContext.Current.CancellationToken);

		request.ShouldBe(new BggWriteRequest(id, BggWriteKind.Remove, 230802, gameId, "Azul", 777, "owner", BggWriteRequestStatus.Queued, 0, null));
	}

	[Fact]
	[Trait("AC", "183UC20")]
	public async Task GetAsync_UnknownRequest_ReturnsNull()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		(await database.Repository.GetAsync(Guid.NewGuid(), TestContext.Current.CancellationToken)).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "183UC20")]
	public async Task StartAttemptAsync_EachCall_ReturnsTheNewCount()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id);

		var first = await database.Repository.StartAttemptAsync(id, _createdAt, TestContext.Current.CancellationToken);
		var second = await database.Repository.StartAttemptAsync(id, _createdAt, TestContext.Current.CancellationToken);

		first.ShouldBe(1);
		second.ShouldBe(2);
		(await database.RequestsAsync()).ShouldHaveSingleItem().Attempts.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "183UC20")]
	public async Task StartAttemptAsync_UnknownRequest_ReturnsNull()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		(await database.Repository.StartAttemptAsync(Guid.NewGuid(), _createdAt, TestContext.Current.CancellationToken)).ShouldBeNull();
	}

	[Theory]
	[InlineData(BggWriteRequestStatus.Cancelled)]
	[InlineData(BggWriteRequestStatus.Sent)]
	[Trait("AC", "112UC3")]
	public async Task StartAttemptAsync_RequestCancelledOrSent_ReturnsNullAndCountsNothing(BggWriteRequestStatus status)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id);
		await CompleteAsync(database, id, status);

		var attempts = await database.Repository.StartAttemptAsync(id, _createdAt, TestContext.Current.CancellationToken);

		attempts.ShouldBeNull();
		(await database.RequestsAsync()).ShouldHaveSingleItem().Attempts.ShouldBe(0);
	}

	[Fact]
	[Trait("AC", "183UC20")]
	public async Task StartAttemptAsync_FailedRequest_CountsTheAttempt()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id);
		await CompleteAsync(database, id, BggWriteRequestStatus.Failed);

		(await database.Repository.StartAttemptAsync(id, _createdAt, TestContext.Current.CancellationToken)).ShouldBe(1);
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task CompleteAsync_RequestAlreadyCancelled_KeepsItCancelledAndStillWritesTheLogRow()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id);
		await CompleteAsync(database, id, BggWriteRequestStatus.Cancelled);

		await CompleteAsync(database, id, BggWriteRequestStatus.Sent);

		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("cancelled");
		(await database.LogAsync()).Count.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task CancelUnfinishedAddAsync_QueuedAddWithAttempts_CancelsItReturnsItsAttemptsAndWritesOneLogRow()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var id = Guid.NewGuid();
		var gameId = Guid.NewGuid();
		await CreateAsync(database, id, gameId);
		await database.Repository.StartAttemptAsync(id, _createdAt, cancellationToken);

		var attempts = await database.Repository.CancelUnfinishedAddAsync(gameId, "owner", "BGG add", _createdAt, cancellationToken);

		attempts.ShouldBe(1);
		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Status.ShouldBe("cancelled");
		var log = (await database.LogAsync()).ShouldHaveSingleItem();
		log.RequestId.ShouldBe(id);
		log.JobType.ShouldBe("BGG add");
		log.Account.ShouldBe("owner");
		log.Result.ShouldBe("cancelled by a remove");
		log.Error.ShouldBeNull();
		log.Attempts.ShouldBe(1);
		using var payload = JsonDocument.Parse(log.Payload);
		payload.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray()
			.ShouldBe(["account", "bggId", "collectionItemId", "gameId", "kind", "name", "requestId"]);
		payload.RootElement.GetProperty("requestId").GetGuid().ShouldBe(id);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("add");
		payload.RootElement.GetProperty("bggId").GetInt32().ShouldBe(230802);
		payload.RootElement.GetProperty("gameId").GetGuid().ShouldBe(gameId);
		payload.RootElement.GetProperty("name").GetString().ShouldBe("Azul");
	}

	[Theory]
	[InlineData(BggWriteRequestStatus.Sent)]
	[InlineData(BggWriteRequestStatus.Failed)]
	[InlineData(BggWriteRequestStatus.Cancelled)]
	[Trait("AC", "112UC3")]
	public async Task CancelUnfinishedAddAsync_AddNotQueued_ReturnsNullAndChangesNothing(BggWriteRequestStatus status)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		var gameId = Guid.NewGuid();
		await CreateAsync(database, id, gameId);
		await CompleteAsync(database, id, status);
		var logRows = (await database.LogAsync()).Count;

		var attempts = await database.Repository.CancelUnfinishedAddAsync(gameId, "owner", "BGG add", _createdAt, TestContext.Current.CancellationToken);

		attempts.ShouldBeNull();
		(await database.LogAsync()).Count.ShouldBe(logRows);
	}

	[Fact]
	[Trait("AC", "112UC3")]
	public async Task CancelUnfinishedAddAsync_OnlyARemoveOfTheGame_ReturnsNull()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		await CreateAsync(database, gameId: gameId, kind: BggWriteKind.Remove);

		(await database.Repository.CancelUnfinishedAddAsync(gameId, "owner", "BGG add", _createdAt, TestContext.Current.CancellationToken)).ShouldBeNull();
	}

	[Theory]
	[InlineData(BggWriteRequestStatus.Queued, null, true)]
	[InlineData(BggWriteRequestStatus.Queued, "Enqueued", true)]
	[InlineData(BggWriteRequestStatus.Queued, "Scheduled", true)]
	[InlineData(BggWriteRequestStatus.Queued, "Processing", true)]
	[InlineData(BggWriteRequestStatus.Queued, "Failed", true)]
	[InlineData(BggWriteRequestStatus.Queued, "Deleted", false)]
	[InlineData(BggWriteRequestStatus.Queued, "Gone", false)]
	[InlineData(BggWriteRequestStatus.Failed, "Enqueued", true)]
	[InlineData(BggWriteRequestStatus.Failed, "Deleted", true)]
	[InlineData(BggWriteRequestStatus.Sent, "Succeeded", false)]
	[InlineData(BggWriteRequestStatus.Cancelled, "Enqueued", false)]
	[Trait("AC", "112UC1")]
	public async Task HasUnresolvedRemoveAsync_RemoveInTheGivenState_ReportsWhetherItIsUnresolved(
		BggWriteRequestStatus status,
		string? jobState,
		bool expected)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Remove);
		await SetUpJobAsync(database, id, 101, jobState);
		if (status != BggWriteRequestStatus.Queued)
			await CompleteAsync(database, id, status);

		var unresolved = await database.Repository.HasUnresolvedRemoveAsync("owner", 230802, TestContext.Current.CancellationToken);

		unresolved.ShouldBe(expected);
	}

	[Fact]
	[Trait("AC", "112UC1")]
	public async Task HasUnresolvedRemoveAsync_QueuedRemoveBeingRetried_ReportsUnresolved()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Remove);
		await SetUpJobAsync(database, id, 101, "Scheduled");
		await database.Repository.StartAttemptAsync(id, _createdAt, TestContext.Current.CancellationToken);

		(await database.Repository.HasUnresolvedRemoveAsync("owner", 230802, TestContext.Current.CancellationToken)).ShouldBeTrue();
	}

	[Fact]
	[Trait("AC", "112UC1")]
	public async Task HasUnresolvedRemoveAsync_DeletedJobMovedBackToEnqueued_ReportsUnresolvedAgain()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Remove);
		await SetUpJobAsync(database, id, 101, "Deleted");
		var cancellationToken = TestContext.Current.CancellationToken;
		(await database.Repository.HasUnresolvedRemoveAsync("owner", 230802, cancellationToken)).ShouldBeFalse();

		await database.SetHangfireJobStateAsync(101, "Enqueued");

		(await database.Repository.HasUnresolvedRemoveAsync("owner", 230802, cancellationToken)).ShouldBeTrue();
	}

	[Fact]
	[Trait("AC", "112UC1")]
	public async Task HasUnresolvedRemoveAsync_UnfinishedRequestsThatDoNotMatch_ReportsResolved()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		await CreateAsync(database, kind: BggWriteKind.Remove, bggId: 1);
		await CreateAsync(database, kind: BggWriteKind.Remove, account: "test");
		await CreateAsync(database, kind: BggWriteKind.Add);

		(await database.Repository.HasUnresolvedRemoveAsync("owner", 230802, TestContext.Current.CancellationToken)).ShouldBeFalse();
	}

	[Fact]
	[Trait("AC", "112UC2")]
	public async Task HasUnresolvedRemoveAsync_RemoveSent_ReportsResolved()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Remove);
		await CompleteAsync(database, id, BggWriteRequestStatus.Sent);

		(await database.Repository.HasUnresolvedRemoveAsync("owner", 230802, TestContext.Current.CancellationToken)).ShouldBeFalse();
	}

	[Theory]
	[InlineData(BggWriteRequestStatus.Queued, null, true)]
	[InlineData(BggWriteRequestStatus.Queued, "Enqueued", true)]
	[InlineData(BggWriteRequestStatus.Queued, "Scheduled", true)]
	[InlineData(BggWriteRequestStatus.Queued, "Deleted", false)]
	[InlineData(BggWriteRequestStatus.Queued, "Gone", false)]
	[InlineData(BggWriteRequestStatus.Sent, "Succeeded", false)]
	[InlineData(BggWriteRequestStatus.Failed, "Enqueued", false)]
	[InlineData(BggWriteRequestStatus.Cancelled, "Enqueued", false)]
	[InlineData(BggWriteRequestStatus.Cancelled, "Processing", true)]
	[InlineData(BggWriteRequestStatus.Cancelled, "Succeeded", false)]
	[InlineData(BggWriteRequestStatus.Queued, "Failed", false)]
	[Trait("AC", "112UC6")]
	public async Task HasUnfinishedEarlierRequestAsync_EarlierRequestInTheGivenState_ReportsWhetherItBlocks(
		BggWriteRequestStatus status,
		string? jobState,
		bool expected)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var earlier = Guid.NewGuid();
		var later = Guid.NewGuid();
		await CreateAsync(database, earlier);
		await SetUpJobAsync(database, earlier, 101, jobState);
		if (status != BggWriteRequestStatus.Queued)
			await CompleteAsync(database, earlier, status);
		await CreateAsync(database, later, kind: BggWriteKind.Remove);

		var blocked = await database.Repository.HasUnfinishedEarlierRequestAsync(later, TestContext.Current.CancellationToken);

		blocked.ShouldBe(expected);
	}

	[Fact]
	[Trait("AC", "112UC6")]
	public async Task HasUnfinishedEarlierRequestAsync_LaterRequestOfTheSameGame_DoesNotBlockTheEarlierOne()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var earlier = Guid.NewGuid();
		await CreateAsync(database, earlier);
		await CreateAsync(database, kind: BggWriteKind.Remove);

		(await database.Repository.HasUnfinishedEarlierRequestAsync(earlier, TestContext.Current.CancellationToken)).ShouldBeFalse();
	}

	[Fact]
	[Trait("AC", "112UC6")]
	public async Task HasUnfinishedEarlierRequestAsync_EarlierRequestOfAnotherBggIdOrAccount_DoesNotBlock()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		await CreateAsync(database, bggId: 1);
		await CreateAsync(database, account: "test");
		var later = Guid.NewGuid();
		await CreateAsync(database, later, kind: BggWriteKind.Remove);

		(await database.Repository.HasUnfinishedEarlierRequestAsync(later, TestContext.Current.CancellationToken)).ShouldBeFalse();
	}

	[Fact]
	[Trait("AC", "112UC6")]
	public async Task HasUnfinishedEarlierRequestAsync_DeletedJobMovedBackToEnqueued_BlocksAgain()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var earlier = Guid.NewGuid();
		var later = Guid.NewGuid();
		await CreateAsync(database, earlier);
		await SetUpJobAsync(database, earlier, 101, "Deleted");
		await CreateAsync(database, later, kind: BggWriteKind.Remove);
		var cancellationToken = TestContext.Current.CancellationToken;
		(await database.Repository.HasUnfinishedEarlierRequestAsync(later, cancellationToken)).ShouldBeFalse();

		await database.SetHangfireJobStateAsync(101, "Enqueued");

		(await database.Repository.HasUnfinishedEarlierRequestAsync(later, cancellationToken)).ShouldBeTrue();
	}

	[Fact]
	[Trait("AC", "112UC6")]
	public async Task HasUnfinishedEarlierRequestAsync_AddCancelledWhileItsAttemptRuns_BlocksTheRemoveUntilTheJobLeavesProcessing()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var add = Guid.NewGuid();
		var remove = Guid.NewGuid();
		var gameId = Guid.NewGuid();
		await CreateAsync(database, add, gameId);
		await SetUpJobAsync(database, add, 101, "Processing");
		await database.Repository.StartAttemptAsync(add, _createdAt, cancellationToken);
		await database.Repository.CancelUnfinishedAddAsync(gameId, "owner", "BGG add", _createdAt, cancellationToken);
		await CreateAsync(database, remove, gameId, BggWriteKind.Remove);

		(await database.Repository.HasUnfinishedEarlierRequestAsync(remove, cancellationToken)).ShouldBeTrue();

		await database.SetHangfireJobStateAsync(101, "Succeeded");

		(await database.Repository.HasUnfinishedEarlierRequestAsync(remove, cancellationToken)).ShouldBeFalse();
	}

	[Fact]
	[Trait("AC", "112UC6")]
	public async Task HasUnfinishedEarlierRequestAsync_RequestsCreatedAtTheSameInstant_OrdersThemBySequence()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var first = Guid.NewGuid();
		var second = Guid.NewGuid();
		await CreateAsync(database, first);
		await CreateAsync(database, second, kind: BggWriteKind.Remove);
		var cancellationToken = TestContext.Current.CancellationToken;

		(await database.Repository.HasUnfinishedEarlierRequestAsync(second, cancellationToken)).ShouldBeTrue();
		(await database.Repository.HasUnfinishedEarlierRequestAsync(first, cancellationToken)).ShouldBeFalse();
	}

	private static async Task SetUpJobAsync(JobsTestDatabase database, Guid requestId, long jobId, string? jobState)
	{
		if (jobState is null)
			return;

		await database.Repository.SetJobAsync(requestId, jobId.ToString(System.Globalization.CultureInfo.InvariantCulture), TestContext.Current.CancellationToken);
		if (jobState != "Gone")
			await database.InsertHangfireJobAsync(jobId, jobState);
	}

	[Fact]
	[Trait("AC", "111UC11")]
	public async Task CompleteAsync_Success_SetsTheStatusAndWritesExactlyOneLogRowWithEveryColumn()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id);
		var started = _createdAt.AddSeconds(5);
		var ended = _createdAt.AddSeconds(8);

		await database.Repository.CompleteAsync(
			new BggWriteCompletion(id, BggWriteRequestStatus.Sent, 555, "BGG add", "owner", """{"requestId":"x","kind":"add"}""", "added", null, 2, started, ended),
			TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Status.ShouldBe("sent");
		request.CollectionItemId.ShouldBe(555);
		var log = (await database.LogAsync()).ShouldHaveSingleItem();
		log.RequestId.ShouldBe(id);
		log.JobType.ShouldBe("BGG add");
		log.Account.ShouldBe("owner");
		log.Payload.ShouldContain("\"kind\": \"add\"");
		log.Result.ShouldBe("added");
		log.Error.ShouldBeNull();
		log.Attempts.ShouldBe(2);
		log.StartedAt.ShouldBe(started.UtcDateTime);
		log.EndedAt.ShouldBe(ended.UtcDateTime);
	}

	[Fact]
	[Trait("AC", "111UC11")]
	public async Task CompleteAsync_Failure_SetsTheStatusFailedKeepsTheCollectionItemIdAndLogsTheError()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Remove, collectionItemId: 777);

		await database.Repository.CompleteAsync(
			new BggWriteCompletion(id, BggWriteRequestStatus.Failed, null, "BGG remove", "owner", "{}", null, "BGG down", 3, _createdAt, _createdAt),
			TestContext.Current.CancellationToken);

		var request = (await database.RequestsAsync()).ShouldHaveSingleItem();
		request.Status.ShouldBe("failed");
		request.CollectionItemId.ShouldBe(777);
		var log = (await database.LogAsync()).ShouldHaveSingleItem();
		log.Error.ShouldBe("BGG down");
		log.Result.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "183UC20")]
	public async Task DeleteAsync_StoredRequest_RemovesIt()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id);

		await database.Repository.DeleteAsync(id, TestContext.Current.CancellationToken);

		(await database.RequestsAsync()).ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "111UC16")]
	public async Task ResetAsync_RequestsAndLogRecords_RemovesAllOfThem()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id);
		await database.Repository.CompleteAsync(
			new BggWriteCompletion(id, BggWriteRequestStatus.Sent, 1, "BGG add", "owner", "{}", "added", null, 1, _createdAt, _createdAt),
			TestContext.Current.CancellationToken);

		await database.Repository.ResetAsync(TestContext.Current.CancellationToken);

		(await database.RequestsAsync()).ShouldBeEmpty();
		(await database.LogAsync()).ShouldBeEmpty();
		(await database.Repository.GetAsync(id, TestContext.Current.CancellationToken)).ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "114UC2")]
	public async Task GetPendingRemoveBggIdsAsync_MixedRequests_ReturnsEachQueuedRemoveOfTheAccountOnce()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var retried = Guid.NewGuid();
		var sent = Guid.NewGuid();
		var failed = Guid.NewGuid();
		await CreateAsync(database, kind: BggWriteKind.Remove, bggId: 1);
		await CreateAsync(database, kind: BggWriteKind.Remove, bggId: 1);
		await CreateAsync(database, retried, kind: BggWriteKind.Remove, bggId: 2);
		await database.Repository.StartAttemptAsync(retried, _createdAt, cancellationToken);
		await CreateAsync(database, sent, kind: BggWriteKind.Remove, bggId: 3);
		await CompleteAsync(database, sent, BggWriteRequestStatus.Sent);
		await CreateAsync(database, failed, kind: BggWriteKind.Remove, bggId: 4);
		await CompleteAsync(database, failed, BggWriteRequestStatus.Failed);
		await CreateAsync(database, kind: BggWriteKind.Add, bggId: 5);
		await CreateAsync(database, kind: BggWriteKind.Remove, bggId: 6, account: "test");

		var ids = await database.Repository.GetPendingRemoveBggIdsAsync("owner", cancellationToken);

		ids.OrderBy(id => id).ShouldBe([1, 2]);
	}

	[Fact]
	[Trait("AC", "192UC10")]
	public async Task LogAttemptAsync_FailedAttempt_WritesOneLogRowAndLeavesTheRequestQueued()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Rating, rating: 8.5m);

		await database.Repository.LogAttemptAsync(
			new BggWriteCompletion(id, BggWriteRequestStatus.Failed, null, "BGG rating", "owner", "{\"rating\":8.5}", null, "boom", 2, _createdAt, _createdAt.AddSeconds(3)),
			cancellationToken);

		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("queued");
		var log = (await database.LogAsync()).ShouldHaveSingleItem();
		log.RequestId.ShouldBe(id);
		log.JobType.ShouldBe("BGG rating");
		log.Error.ShouldBe("boom");
		log.Result.ShouldBeNull();
		log.Attempts.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "192UC10")]
	public async Task CompleteAsync_SentRating_WritesOneLogRowAndMarksTheRequestSent()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Rating, rating: 8.5m);

		await CompleteAsync(database, id, BggWriteRequestStatus.Sent);

		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("sent");
		(await database.LogAsync()).ShouldHaveSingleItem().RequestId.ShouldBe(id);
	}

	[Fact]
	[Trait("AC", "192UC7")]
	public async Task GetAsync_RatingRequest_ReturnsTheRating()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Rating, rating: 8.5m);

		var request = await database.Repository.GetAsync(id, TestContext.Current.CancellationToken);

		request.ShouldNotBeNull();
		request.Kind.ShouldBe(BggWriteKind.Rating);
		request.Rating.ShouldBe(8.5m);
	}

	[Theory]
	[Trait("AC", "192UC2")]
	[InlineData("0.5")]
	[InlineData("7.3")]
	[InlineData("11")]
	public async Task CreateAsync_RatingNotInSteps_IsRefusedByTheDatabase(string rating)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Should.ThrowAsync<Npgsql.PostgresException>(
			() => CreateAsync(database, kind: BggWriteKind.Rating, rating: decimal.Parse(rating, System.Globalization.CultureInfo.InvariantCulture)));
	}

	[Fact]
	[Trait("AC", "192UC2")]
	public async Task CreateAsync_RatingOnAnAddRequest_IsRefusedByTheDatabase()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Should.ThrowAsync<Npgsql.PostgresException>(() => CreateAsync(database, kind: BggWriteKind.Add, rating: 8m));
	}

	[Theory]
	[Trait("AC", "194UC2")]
	[InlineData(0)]
	[InlineData(6)]
	public async Task CreateAsync_WeightVoteOutsideOneToFive_IsRefusedByTheDatabase(int weightVote)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Should.ThrowAsync<Npgsql.PostgresException>(
			() => CreateAsync(database, kind: BggWriteKind.Weight, weightVote: weightVote));
	}

	[Fact]
	[Trait("AC", "194UC2")]
	public async Task CreateAsync_WeightVoteOnARatingRequest_IsRefusedByTheDatabase()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Should.ThrowAsync<Npgsql.PostgresException>(
			() => CreateAsync(database, kind: BggWriteKind.Rating, weightVote: 3));
	}

	[Fact]
	[Trait("AC", "194UC4")]
	public async Task GetAsync_WeightRequest_ReturnsTheVote()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Weight, weightVote: 3);

		var request = await database.Repository.GetAsync(id, TestContext.Current.CancellationToken);

		request.ShouldNotBeNull();
		request.Kind.ShouldBe(BggWriteKind.Weight);
		request.WeightVote.ShouldBe(3);
		request.Rating.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "194UC6")]
	public async Task GetAsync_ClearWeightRequest_ReturnsNoVote()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Weight, weightVote: null);

		var request = await database.Repository.GetAsync(id, TestContext.Current.CancellationToken);

		request.ShouldNotBeNull();
		request.WeightVote.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "194UC8")]
	public async Task CancelUnsentAsync_WeightRequest_WritesOneLogRowWithTheVoteInThePayload()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, kind: BggWriteKind.Weight, weightVote: 4);

		await database.Repository.CancelUnsentAsync(id, "owner", "BGG weight vote", _createdAt, TestContext.Current.CancellationToken);

		var log = (await database.LogAsync()).ShouldHaveSingleItem();
		log.JobType.ShouldBe("BGG weight vote");
		using var payload = System.Text.Json.JsonDocument.Parse(log.Payload);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("weight");
		payload.RootElement.GetProperty("weightVote").GetInt32().ShouldBe(4);
	}

	[Theory]
	[Trait("AC", "194UC4")]
	[InlineData(BggWriteRequestStatus.Queued, true)]
	[InlineData(BggWriteRequestStatus.Failed, false)]
	public async Task HasUnfinishedEarlierRequestAsync_EarlierRatingOfTheSameGame_HoldsBackAWeightVoteOnlyWhileItIsQueued(
		BggWriteRequestStatus status,
		bool expected)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var gameId = Guid.NewGuid();
		var rating = Guid.NewGuid();
		var weight = Guid.NewGuid();
		await CreateAsync(database, rating, gameId, BggWriteKind.Rating, rating: 7m);
		await SetUpJobAsync(database, rating, 101, "Enqueued");
		if (status != BggWriteRequestStatus.Queued)
			await CompleteAsync(database, rating, status);
		await CreateAsync(database, weight, gameId, BggWriteKind.Weight, weightVote: 3);

		(await database.Repository.HasUnfinishedEarlierRequestAsync(weight, TestContext.Current.CancellationToken)).ShouldBe(expected);
	}

	[Theory]
	[Trait("AC", "195UC2")]
	[InlineData(7)]
	[InlineData(0)]
	[InlineData(22)]
	public async Task CreateAsync_AgeVoteNotOneOfTheBggAges_IsRefusedByTheDatabase(int ageVote)
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Should.ThrowAsync<Npgsql.PostgresException>(
			() => CreateAsync(database, kind: BggWriteKind.Age, ageVote: ageVote));
	}

	[Fact]
	[Trait("AC", "195UC2")]
	public async Task CreateAsync_AgeVoteOnAWeightRequest_IsRefusedByTheDatabase()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);

		await Should.ThrowAsync<Npgsql.PostgresException>(
			() => CreateAsync(database, kind: BggWriteKind.Weight, weightVote: 3, ageVote: 10));
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task GetAsync_AgeRequest_ReturnsTheVoteAndNoRecordedMaximumAge()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, Guid.NewGuid(), BggWriteKind.Age, ageVote: 10);

		var request = await database.Repository.GetAsync(id, TestContext.Current.CancellationToken);

		request.ShouldNotBeNull();
		request.Kind.ShouldBe(BggWriteKind.Age);
		request.AgeVote.ShouldBe(10);
		request.MaximumAgeRead.ShouldBeFalse();
		request.KeptMaximumAge.ShouldBeNull();
		request.WeightVote.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task CreateAsync_AgeRequestWhileAnOlderOneOfTheGameHasARecordedMaximumAge_CarriesTheValue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var older = Guid.NewGuid();
		var newer = Guid.NewGuid();
		await CreateAsync(database, older, gameId, BggWriteKind.Age);
		await database.Repository.RecordKeptMaximumAgeAsync(older, 14, _createdAt, cancellationToken);

		await CreateAsync(database, newer, gameId, BggWriteKind.Age, ageVote: 8, idempotencyKey: $"age:{newer}");

		var request = await database.Repository.GetAsync(newer, cancellationToken);
		request.ShouldNotBeNull();
		request.MaximumAgeRead.ShouldBeTrue();
		request.KeptMaximumAge.ShouldBe(14);
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task CreateAsync_AgeRequestAfterASentAgeRequest_CarriesNothing()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var older = Guid.NewGuid();
		var newer = Guid.NewGuid();
		await CreateAsync(database, older, gameId, BggWriteKind.Age);
		await database.Repository.RecordKeptMaximumAgeAsync(older, 14, _createdAt, cancellationToken);
		await database.ExecuteAsync("update bgg_write_requests set status = 'sent'");

		await CreateAsync(database, newer, gameId, BggWriteKind.Age, ageVote: 8, idempotencyKey: $"age:{newer}");

		var request = await database.Repository.GetAsync(newer, cancellationToken);
		request.ShouldNotBeNull();
		request.MaximumAgeRead.ShouldBeFalse();
		request.KeptMaximumAge.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "195UC3")]
	public async Task CreateAsync_AgeRequestOfAnotherGame_CarriesNothing()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var older = Guid.NewGuid();
		var newer = Guid.NewGuid();
		await CreateAsync(database, older, Guid.NewGuid(), BggWriteKind.Age);
		await database.Repository.RecordKeptMaximumAgeAsync(older, 14, _createdAt, cancellationToken);

		await CreateAsync(database, newer, Guid.NewGuid(), BggWriteKind.Age, ageVote: 8);

		(await database.Repository.GetAsync(newer, cancellationToken))!.MaximumAgeRead.ShouldBeFalse();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task RecordKeptMaximumAgeAsync_SecondRecord_KeepsTheFirstValue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var id = Guid.NewGuid();
		await CreateAsync(database, id, Guid.NewGuid(), BggWriteKind.Age);

		var first = await database.Repository.RecordKeptMaximumAgeAsync(id, 14, _createdAt, cancellationToken);
		var second = await database.Repository.RecordKeptMaximumAgeAsync(id, 8, _createdAt.AddMinutes(1), cancellationToken);

		first.ShouldBe(14);
		second.ShouldBe(14);
		var request = await database.Repository.GetAsync(id, cancellationToken);
		request!.KeptMaximumAge.ShouldBe(14);
		request.MaximumAgeRead.ShouldBeTrue();
	}

	[Fact]
	[Trait("AC", "195UC6")]
	public async Task RecordKeptMaximumAgeAsync_NoMaximumAge_RecordsThatBggWasReadAndHoldsNone()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var id = Guid.NewGuid();
		await CreateAsync(database, id, Guid.NewGuid(), BggWriteKind.Age);

		var stored = await database.Repository.RecordKeptMaximumAgeAsync(id, null, _createdAt, cancellationToken);

		stored.ShouldBeNull();
		var request = await database.Repository.GetAsync(id, cancellationToken);
		request!.MaximumAgeRead.ShouldBeTrue();
		request.KeptMaximumAge.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task CarryKeptMaximumAgeAsync_ValueRecordedAfterTheRequestWasCreated_PicksItUp()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var gameId = Guid.NewGuid();
		var older = Guid.NewGuid();
		var newer = Guid.NewGuid();
		await CreateAsync(database, older, gameId, BggWriteKind.Age);
		await CreateAsync(database, newer, gameId, BggWriteKind.Age, ageVote: 8, idempotencyKey: $"age:{newer}");
		await database.Repository.RecordKeptMaximumAgeAsync(older, 14, _createdAt, cancellationToken);

		var (read, kept) = await database.Repository.CarryKeptMaximumAgeAsync(newer, cancellationToken);

		read.ShouldBeTrue();
		kept.ShouldBe(14);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task CarryKeptMaximumAgeAsync_NothingRecordedBefore_ReturnsNotRead()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, Guid.NewGuid(), BggWriteKind.Age, ageVote: 8);

		var (read, kept) = await database.Repository.CarryKeptMaximumAgeAsync(id, TestContext.Current.CancellationToken);

		read.ShouldBeFalse();
		kept.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task CancelUnsentAsync_FailedAgeRequestWithARecordedMaximumAge_CancelsNothing()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var id = Guid.NewGuid();
		await CreateAsync(database, id, Guid.NewGuid(), BggWriteKind.Age);
		await database.Repository.RecordKeptMaximumAgeAsync(id, 14, _createdAt, cancellationToken);
		await database.ExecuteAsync("update bgg_write_requests set status = 'failed', job_id = '7'");

		var jobId = await database.Repository.CancelUnsentAsync(id, "owner", "BGG age vote", _createdAt, cancellationToken);

		jobId.ShouldBeNull();
		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("failed");
		(await database.LogAsync()).ShouldBeEmpty();
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task CancelUnsentAsync_AgeRequestWithNoRecordedMaximumAge_CancelsItAndLogsTheVote()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var id = Guid.NewGuid();
		await CreateAsync(database, id, Guid.NewGuid(), BggWriteKind.Age, ageVote: 10);

		await database.Repository.CancelUnsentAsync(id, "owner", "BGG age vote", _createdAt, TestContext.Current.CancellationToken);

		(await database.RequestsAsync()).ShouldHaveSingleItem().Status.ShouldBe("cancelled");
		var log = (await database.LogAsync()).ShouldHaveSingleItem();
		log.JobType.ShouldBe("BGG age vote");
		using var payload = JsonDocument.Parse(log.Payload);
		payload.RootElement.GetProperty("kind").GetString().ShouldBe("age");
		payload.RootElement.GetProperty("ageVote").GetInt32().ShouldBe(10);
		payload.RootElement.GetProperty("keptMaximumAge").ValueKind.ShouldBe(JsonValueKind.Null);
	}

	[Fact]
	[Trait("AC", "195UC5")]
	public async Task ReopenAsync_FailedAgeRequestWithARecordedMaximumAge_KeepsTheRecordedValue()
	{
		var database = await JobsTestDatabase.CreateAsync(_postgres);
		var cancellationToken = TestContext.Current.CancellationToken;
		var id = Guid.NewGuid();
		await CreateAsync(database, id, Guid.NewGuid(), BggWriteKind.Age);
		await database.Repository.RecordKeptMaximumAgeAsync(id, 14, _createdAt, cancellationToken);
		await database.ExecuteAsync("update bgg_write_requests set status = 'failed', job_id = '7'");

		await database.Repository.ReopenAsync(id, "owner", "BGG age vote", _createdAt, cancellationToken);

		var request = await database.Repository.GetAsync(id, cancellationToken);
		request!.Status.ShouldBe(BggWriteRequestStatus.Queued);
		request.KeptMaximumAge.ShouldBe(14);
		request.MaximumAgeRead.ShouldBeTrue();
	}

	private static Task CompleteAsync(JobsTestDatabase database, Guid id, BggWriteRequestStatus status) =>
		database.Repository.CompleteAsync(
			new BggWriteCompletion(id, status, null, "BGG remove", "owner", "{}", null, null, 1, _createdAt, _createdAt),
			TestContext.Current.CancellationToken);

	private static Task<bool> CreateAsync(
		JobsTestDatabase database,
		Guid? id = null,
		Guid? gameId = null,
		BggWriteKind kind = BggWriteKind.Add,
		long? collectionItemId = null,
		int bggId = 230802,
		string account = "owner",
		decimal? rating = null,
		int? weightVote = null,
		int? ageVote = null,
		string? idempotencyKey = null)
	{
		var game = gameId ?? Guid.NewGuid();
		Guid? rowGame = account == "owner" ? game : null;
		return database.Repository.CreateAsync(
			id ?? Guid.NewGuid(),
			kind,
			bggId,
			rowGame,
			"Azul",
			collectionItemId,
			account,
			idempotencyKey ?? $"{kind.ToString().ToLowerInvariant()}:{game}",
			_createdAt,
			rating,
			weightVote,
			ageVote,
			TestContext.Current.CancellationToken);
	}
}