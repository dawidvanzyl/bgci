using BggIntegration.Application.DTOs;
using BggIntegration.Application.Models;
using BggIntegration.Application.Queries;
using BggIntegration.Testing;
using BggIntegration.Testing.Factories;
using GameCollection.Application.Queries;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace BggIntegration.Application.Tests.Queries;

public sealed class GetSyncStatusQueryHandlerTests : IClassFixture<BggIntegrationTestFixture>
{
	private static readonly DateTimeOffset _nextSync = new(2026, 12, 4, 4, 0, 0, TimeSpan.Zero);
	private static readonly DateTimeOffset _nextRefresh = new(2026, 12, 4, 4, 30, 0, TimeSpan.Zero);

	private readonly BggIntegrationTestContext _context;

	public GetSyncStatusQueryHandlerTests(BggIntegrationTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_context.Services.HasNoRuns();
		_context.Services.HasNextRuns(_nextSync, _nextRefresh);
		_context.Services.HasLocalGames();
	}

	[Fact]
	[Trait("AC", "145UC1")]
	public async Task Handle_LoggedRuns_ReturnsEachLastRunAndItsNextRun()
	{
		var sync = BggSyncRunRecordFactory.Create(BggSyncTrigger.Manual, BggSyncRunResult.Succeeded);
		var refresh = BggRefreshRunRecordFactory.Create(result: BggSyncRunResult.Stopped, error: "BGG was unavailable: raw");
		_context.Services.HasLatestSyncRun(sync);
		_context.Services.HasLatestRefreshRun(refresh);

		var status = await ReadAsync();

		status.MembershipSync.ShouldBe(new MembershipSyncStatusDto(
			new MembershipSyncRunDto(sync.EndedAt, BggSyncRunResult.Succeeded, null, true),
			_nextSync));
		status.Refresh.NextRunAt.ShouldBe(_nextRefresh);
		var lastRefresh = status.Refresh.LastRun.ShouldNotBeNull();
		lastRefresh.EndedAt.ShouldBe(refresh.EndedAt);
		lastRefresh.Result.ShouldBe(BggSyncRunResult.Stopped);
		lastRefresh.Message.ShouldBe("BGG was unavailable.");
	}

	[Theory]
	[InlineData(BggSyncRunResult.Succeeded, null, null)]
	[InlineData(BggSyncRunResult.Stopped, null, "BGG was unavailable.")]
	[InlineData(BggSyncRunResult.Stopped, BggRunFailure.BggUnavailable, "BGG was unavailable.")]
	[InlineData(BggSyncRunResult.Stopped, BggRunFailure.JobsServiceStopped, "The jobs service stopped during the run.")]
	[InlineData(BggSyncRunResult.Failed, BggRunFailure.CollectionRead, "Could not read your BGG collection. BGG sent a response the app could not read. Try again later.")]
	[InlineData(BggSyncRunResult.Failed, null, "The sync failed.")]
	[Trait("AC", "145UC1")]
	public async Task Handle_LatestSyncRun_ReturnsAFixedMessageInPlaceOfTheStoredError(
		BggSyncRunResult result,
		BggRunFailure? failure,
		string? message)
	{
		_context.Services.HasLatestSyncRun(BggSyncRunRecordFactory.Create(
			BggSyncTrigger.Scheduled, result, "Failed to connect to 10.0.0.7:5432", failure));

		var run = (await ReadAsync()).MembershipSync.LastRun.ShouldNotBeNull();

		run.Message.ShouldBe(message);
		run.Manual.ShouldBeFalse();
	}

	[Theory]
	[InlineData(BggSyncRunResult.Failed, BggRunFailure.Save, 0, "The refresh ended early because the app could not save the game details. Check that the app is running, then try again.")]
	[InlineData(BggSyncRunResult.Failed, null, 2, "The refresh failed.")]
	[InlineData(BggSyncRunResult.Succeeded, null, 0, null)]
	[InlineData(BggSyncRunResult.Succeeded, null, 1, "1 game could not be refreshed. BGG sent no details for it.")]
	[InlineData(BggSyncRunResult.Succeeded, null, 2, "2 games could not be refreshed. BGG sent no details for them.")]
	[Trait("AC", "145UC1")]
	public async Task Handle_LatestRefreshRun_ReturnsTheMessageOfItsOutcome(
		BggSyncRunResult result,
		BggRunFailure? failure,
		int failedGames,
		string? message)
	{
		_context.Services.HasLatestRefreshRun(BggRefreshRunRecordFactory.Create(
			failedBggIds: Enumerable.Range(1, failedGames).ToList(), result: result, error: "raw", failure: failure));

		var run = (await ReadAsync()).Refresh.LastRun.ShouldNotBeNull();

		run.Message.ShouldBe(message);
	}

	[Fact]
	[Trait("AC", "145UC2")]
	public async Task Handle_LatestRefreshRun_ReturnsItsChangedAndFailedCounts()
	{
		_context.Services.HasLatestRefreshRun(BggRefreshRunRecordFactory.Create(refreshed: 9, changed: 5, failedBggIds: [13, 3179]));

		var run = (await ReadAsync()).Refresh.LastRun.ShouldNotBeNull();

		(run.Changed, run.Failed).ShouldBe((5, 2));
	}

	[Fact]
	[Trait("AC", "145UC3")]
	public async Task Handle_RefreshRunWithFailedGames_NamesThemFromOneReadOfTheCollection()
	{
		_context.Services.HasLatestRefreshRun(BggRefreshRunRecordFactory.Create(failedBggIds: [230802, 999]));
		_context.Services.HasRunErrors(BggRunErrorRecordFactory.Create(
			BggRunJob.Refresh, result: BggSyncRunResult.Succeeded, failedBggIds: [230802, 999]));
		_context.Services.HasLocalGames(
			CollectedGameDtoFactory.Create(bggId: 230802, name: "Azul"),
			CollectedGameDtoFactory.Create(bggId: 13, name: "Catan"),
			CollectedGameDtoFactory.Create(bggId: null, bggStatus: null));

		var status = await ReadAsync();

		FailedGameDto[] expected = [new(230802, "Azul"), new(999, null)];
		status.Refresh.LastRun.ShouldNotBeNull().FailedGames.ShouldBe(expected);
		status.RecentErrors.ShouldHaveSingleItem().FailedGames.ShouldBe(expected);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.IsAny<GetAllGamesQuery>(), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "145UC3")]
	public async Task Handle_TwoGamesWithTheFailedBggId_NamesItOnce()
	{
		_context.Services.HasLatestRefreshRun(BggRefreshRunRecordFactory.Create(failedBggIds: [13]));
		_context.Services.HasLocalGames(
			CollectedGameDtoFactory.Create(bggId: 13, name: "Catan"),
			CollectedGameDtoFactory.Create(bggId: 13, name: "Catan"));

		var status = await ReadAsync();

		status.Refresh.LastRun.ShouldNotBeNull().FailedGames.ShouldHaveSingleItem().Name.ShouldBe("Catan");
	}

	[Fact]
	[Trait("AC", "145UC4")]
	public async Task Handle_RunErrors_ReturnsEveryOneInTheirOrderWithTheTotal()
	{
		var at = new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);
		_context.Services.HasRunErrors(
			BggRunErrorRecordFactory.Create(BggRunJob.MembershipSync, BggSyncTrigger.Manual, endedAt: at),
			BggRunErrorRecordFactory.Create(
				BggRunJob.Refresh, result: BggSyncRunResult.Succeeded, failedBggIds: [13], endedAt: at.AddHours(-1)),
			BggRunErrorRecordFactory.Create(
				result: BggSyncRunResult.Stopped, failure: BggRunFailure.BggUnavailable, endedAt: at.AddHours(-2)),
			BggRunErrorRecordFactory.Create(BggRunJob.Refresh, failure: BggRunFailure.Save, endedAt: at.AddHours(-3)));
		_context.Services.HasLocalGames(CollectedGameDtoFactory.Create(bggId: 13, name: "Catan"));

		var status = await ReadAsync();

		status.ErrorCount.ShouldBe(4);
		status.RecentErrors.Select(e => (e.EndedAt, e.Job, e.Manual, e.Result)).ShouldBe(
		[
			(at, BggRunJob.MembershipSync, true, BggSyncRunResult.Failed),
			(at.AddHours(-1), BggRunJob.Refresh, false, BggSyncRunResult.Succeeded),
			(at.AddHours(-2), BggRunJob.MembershipSync, false, BggSyncRunResult.Stopped),
			(at.AddHours(-3), BggRunJob.Refresh, false, BggSyncRunResult.Failed)
		]);
		status.RecentErrors.Select(e => e.Message).ShouldBe(
		[
			"The sync failed.",
			"1 game could not be refreshed. BGG sent no details for it.",
			"BGG was unavailable.",
			"The refresh ended early because the app could not save the game details. Check that the app is running, then try again."
		]);
		status.RecentErrors[1].FailedGames.ShouldHaveSingleItem().Name.ShouldBe("Catan");
	}

	[Fact]
	[Trait("AC", "145UC5")]
	public async Task Handle_NoRuns_ReturnsNoLastRunAndNoErrorsButTheNextRuns()
	{
		var status = await ReadAsync();

		status.MembershipSync.ShouldBe(new MembershipSyncStatusDto(null, _nextSync));
		status.Refresh.ShouldBe(new RefreshStatusDto(null, _nextRefresh));
		status.RecentErrors.ShouldBeEmpty();
		status.ErrorCount.ShouldBe(0);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.IsAny<GetAllGamesQuery>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	private Task<SyncStatusDto> ReadAsync() =>
		_context.ServiceProvider.GetRequiredService<GetSyncStatusQueryHandler>()
			.Handle(new GetSyncStatusQuery(), TestContext.Current.CancellationToken);
}