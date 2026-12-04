using BggIntegration.Application.DTOs;
using BggIntegration.Application.Models;
using BggIntegration.Application.Queries;
using BggIntegration.Testing;
using BggIntegration.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace BggIntegration.Application.Tests.Queries;

public sealed class GetBggSyncStatusQueryHandlerTests : IClassFixture<BggIntegrationTestFixture>
{
	private static readonly DateTimeOffset _startedAt = new(2026, 12, 2, 4, 0, 0, TimeSpan.Zero);

	private readonly BggIntegrationTestContext _context;

	public GetBggSyncStatusQueryHandlerTests(BggIntegrationTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_context.Services.HasLatestSyncRun(BggSyncRunRecordFactory.Create(result: BggSyncRunResult.Failed, error: "older run"));
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task Handle_QueuedJob_ReturnsQueuedRatherThanTheOlderRun()
	{
		_context.Services.HasActiveSyncJob(new BggSyncActiveJob(BggSyncRunState.Queued, BggSyncTrigger.Manual, null));

		var status = await ReadAsync();

		status.ShouldBe(new BggSyncStatusDto(BggSyncRunState.Queued, BggSyncTrigger.Manual, null, null, null, null));
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task Handle_RunningJob_ReturnsRunningWithItsStart()
	{
		_context.Services.HasActiveSyncJob(new BggSyncActiveJob(BggSyncRunState.Running, BggSyncTrigger.Scheduled, _startedAt));

		var status = await ReadAsync();

		status.ShouldBe(new BggSyncStatusDto(BggSyncRunState.Running, BggSyncTrigger.Scheduled, null, _startedAt, null, null));
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task Handle_NoActiveJob_ReturnsTheLatestRunAsEnded()
	{
		var run = BggSyncRunRecordFactory.Create(BggSyncTrigger.Scheduled, BggSyncRunResult.Stopped, "BGG was unavailable: No answer from BGG.");
		_context.Services.HasLatestSyncRun(run);

		var status = await ReadAsync();

		status.ShouldBe(new BggSyncStatusDto(
			BggSyncRunState.Ended, BggSyncTrigger.Scheduled, BggSyncRunResult.Stopped, run.StartedAt, run.EndedAt, run.Error));
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task Handle_LatestRunFailed_ReturnsAFixedErrorInPlaceOfTheStoredOne()
	{
		_context.Services.HasLatestSyncRun(BggSyncRunRecordFactory.Create(result: BggSyncRunResult.Failed, error: "Failed to connect to 10.0.0.7:5432"));

		var status = (await ReadAsync()).ShouldNotBeNull();

		status.Result.ShouldBe(BggSyncRunResult.Failed);
		status.Error.ShouldBe("The sync failed.");
	}

	[Fact]
	[Trait("AC", "141UC7")]
	public async Task Handle_NoJobAndNoRun_ReturnsNothing()
	{
		_context.Services.SyncRunLogMock.Reset();

		(await ReadAsync()).ShouldBeNull();
	}

	private Task<BggSyncStatusDto?> ReadAsync() =>
		_context.ServiceProvider.GetRequiredService<GetBggSyncStatusQueryHandler>()
			.Handle(new GetBggSyncStatusQuery(), TestContext.Current.CancellationToken);
}