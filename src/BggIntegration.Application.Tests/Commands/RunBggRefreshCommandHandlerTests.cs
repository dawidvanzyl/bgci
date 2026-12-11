using BggIntegration.Application.Commands;
using BggIntegration.Application.Exceptions;
using BggIntegration.Application.Models;
using BggIntegration.Testing;
using BggIntegration.Testing.Factories;
using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace BggIntegration.Application.Tests.Commands;

public sealed class RunBggRefreshCommandHandlerTests : IClassFixture<BggIntegrationTestFixture>
{
	private readonly BggIntegrationTestContext _context;
	private readonly List<BggRefreshRunRecord> _runs;
	private readonly List<RefreshGamesFromBggCommand> _applied;

	public RunBggRefreshCommandHandlerTests(BggIntegrationTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_context.Services.HasDueGames();
		_runs = _context.Services.CaptureRefreshRuns();
		_applied = _context.Services.AppliesRefreshes();
	}

	[Fact]
	[Trait("AC", "142UC7")]
	public async Task Handle_FortyFiveDueGames_ReadsThemInThreeBatchesInTheirOrder()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.CreateMany(45));
		var batches = _context.Clients.AnswersBatches();

		await RunAsync();

		batches.Select(b => b.Length).ShouldBe([20, 20, 5]);
		batches.SelectMany(b => b).ShouldBe(Enumerable.Range(1, 45));
		_runs.ShouldHaveSingleItem().Refreshed.ShouldBe(45);
	}

	[Fact]
	[Trait("AC", "183UC2")]
	public async Task Handle_SeveralBatches_WaitsBetweenTheReadsAndNotBeforeTheFirst()
	{
		_context.BatchDelaySeconds = 5.5;
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.CreateMany(21));
		var batches = _context.Clients.AnswersBatches();

		var run = RunAsync();

		batches.Count.ShouldBe(1);
		_context.Time.Advance(TimeSpan.FromSeconds(5.4));
		batches.Count.ShouldBe(1);
		_context.Time.Advance(TimeSpan.FromSeconds(0.1));
		await run;
		batches.Count.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "142UC8")]
	public async Task Handle_ParentAndItsExpansionAreCandidates_ReadsBothInTheSameRun()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.Create(bggId: 13), BggRefreshCandidateDtoFactory.Create(bggId: 325));
		var batches = _context.Clients.AnswersBatches();

		await RunAsync();

		batches.ShouldHaveSingleItem().ShouldBe([13, 325]);
		_applied.ShouldHaveSingleItem().Games.Count.ShouldBe(2);
	}

	[Fact]
	[Trait("AC", "183UC3")]
	public async Task Handle_TwoGamesWithOneBggId_ReadsTheIdOnceAndRefreshesBoth()
	{
		var first = BggRefreshCandidateDtoFactory.Create(bggId: 13);
		var second = BggRefreshCandidateDtoFactory.Create(bggId: 13);
		_context.Services.HasDueGames(first, second);
		var batches = _context.Clients.AnswersBatches();

		await RunAsync();

		batches.ShouldHaveSingleItem().ShouldBe([13]);
		_applied.ShouldHaveSingleItem().Games.Select(g => g.GameId).ShouldBe([first.GameId, second.GameId]);
	}

	[Fact]
	[Trait("AC", "142UC9")]
	public async Task Handle_BggLeavesOneGameOut_RefreshesTheOthersAndRecordsItAsFailed()
	{
		var kept = BggRefreshCandidateDtoFactory.Create(bggId: 13);
		var leftOut = BggRefreshCandidateDtoFactory.Create(bggId: 230802);
		_context.Services.HasDueGames(kept, leftOut);
		_context.Clients.AnswersBatches(leftOut: 230802);

		await RunAsync();

		_applied.ShouldHaveSingleItem().Games.ShouldHaveSingleItem().GameId.ShouldBe(kept.GameId);
		var run = _runs.ShouldHaveSingleItem();
		run.FailedBggIds.ShouldBe([230802]);
		run.Result.ShouldBe(BggSyncRunResult.Succeeded);
	}

	[Fact]
	[Trait("AC", "142UC9")]
	public async Task Handle_AGameThatCannotBeApplied_IsRecordedByItsBggId()
	{
		var refused = BggRefreshCandidateDtoFactory.Create(bggId: 13);
		_context.Services.HasDueGames(refused, BggRefreshCandidateDtoFactory.Create(bggId: 230802));
		_context.Services.AppliesRefreshes(refused.GameId);
		_context.Clients.AnswersBatches();

		await RunAsync();

		var run = _runs.ShouldHaveSingleItem();
		run.FailedBggIds.ShouldBe([13]);
		run.Refreshed.ShouldBe(1);
		run.Result.ShouldBe(BggSyncRunResult.Succeeded);
	}

	[Theory]
	[InlineData("No answer from BGG.")]
	[InlineData("BGG did not answer in time.")]
	[InlineData("BGG answered with status 503.")]
	[InlineData("BGG answered with status 429.")]
	[Trait("AC", "142UC10")]
	public async Task Handle_BggBecomesUnavailable_KeepsTheAppliedBatchLogsStoppedAndFails(string message)
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.CreateMany(25));
		var unavailable = new BggUnavailableException(message, new HttpRequestException());
		SecondBatchThrows(unavailable);

		var thrown = await Should.ThrowAsync<BggUnavailableException>(RunAsync);

		thrown.ShouldBeSameAs(unavailable);
		_applied.ShouldHaveSingleItem().Games.Count.ShouldBe(20);
		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Stopped);
		run.Error.ShouldBe($"BGG was unavailable: {message}");
		run.Refreshed.ShouldBe(20);
		run.Changed.ShouldBe(20);
	}

	[Fact]
	[Trait("AC", "183UC4")]
	public async Task Handle_ABatchFailsForGood_LogsFailedAndKeepsTheAppliedBatch()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.CreateMany(25));
		SecondBatchThrows(new HttpRequestException("BGG answered 401."));

		await Should.ThrowAsync<HttpRequestException>(RunAsync);

		_applied.ShouldHaveSingleItem();
		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Failed);
		run.Error.ShouldBe("BGG answered 401.");
	}

	[Fact]
	[Trait("AC", "183UC4")]
	public async Task Handle_CancelledDuringTheRun_LogsStopped()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.Create());
		using var cancellation = new CancellationTokenSource();
		_context.Clients.BggClientMock
			.Setup(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
			.Callback(cancellation.Cancel)
			.ThrowsAsync(new OperationCanceledException());

		await Should.ThrowAsync<OperationCanceledException>(() => HandleAsync(cancellation.Token));

		_runs.ShouldHaveSingleItem().Result.ShouldBe(BggSyncRunResult.Stopped);
	}

	[Fact]
	[Trait("AC", "142UC11")]
	public async Task Handle_ARunThatEnds_LogsOneRecordWithItsCountsAndTimes()
	{
		var startedAt = _context.Time.GetUtcNow();
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.Create(bggId: 13), BggRefreshCandidateDtoFactory.Create(bggId: 230802));
		_context.Clients.AnswersBatches(leftOut: 230802);
		_context.Services.MediatorMock
			.Setup(m => m.Send(It.IsAny<RefreshGamesFromBggCommand>(), It.IsAny<CancellationToken>()))
			.Callback(() => _context.Time.Advance(TimeSpan.FromSeconds(3)))
			.ReturnsAsync(new RefreshGamesFromBggResult(1, 1, []));

		await RunAsync();

		var run = _runs.ShouldHaveSingleItem();
		run.JobType.ShouldBe("BGG refresh");
		run.Account.ShouldBe("owner");
		run.Refreshed.ShouldBe(1);
		run.Changed.ShouldBe(1);
		run.FailedBggIds.ShouldBe([230802]);
		run.Result.ShouldBe(BggSyncRunResult.Succeeded);
		run.Error.ShouldBeNull();
		run.StartedAt.ShouldBe(startedAt);
		run.EndedAt.ShouldBe(startedAt.AddSeconds(3));
	}

	[Fact]
	[Trait("AC", "143UC4")]
	public async Task Handle_BggReportsARatingCountAndRank_PassesBothToTheRefresh()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.Create(bggId: 13));
		_context.Clients.HasBatchDetails(BggGameDetailsFactory.Create(bggId: 13, ratingCount: 52900, rank: 512));

		await RunAsync();

		var refresh = _applied.ShouldHaveSingleItem().Games.ShouldHaveSingleItem();
		(refresh.BggRatingCount, refresh.BggRank).ShouldBe((52900, 512));
	}

	[Fact]
	[Trait("AC", "142UC11")]
	public async Task Handle_NoDueGame_LogsASucceededRunWithoutCallingBgg()
	{
		await RunAsync();

		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Succeeded);
		run.Refreshed.ShouldBe(0);
		run.Changed.ShouldBe(0);
		run.FailedBggIds.ShouldBeEmpty();
		_context.Clients.BggClientMock.Invocations.ShouldBeEmpty();
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.IsAny<IRequest<RefreshGamesFromBggResult>>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "145UC1")]
	public async Task Handle_GameDetailsThatCannotBeSaved_RecordsASaveFailure()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.Create(bggId: 13));
		_context.Clients.AnswersBatches();
		_context.Services.MediatorMock
			.Setup(m => m.Send(It.IsAny<RefreshGamesFromBggCommand>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("Failed to connect to 10.0.0.7:5432"));

		await Should.ThrowAsync<InvalidOperationException>(RunAsync);

		var run = _runs.ShouldHaveSingleItem();
		run.Result.ShouldBe(BggSyncRunResult.Failed);
		run.Failure.ShouldBe(BggRunFailure.Save);
		run.Error.ShouldBe("Failed to connect to 10.0.0.7:5432");
	}

	[Fact]
	[Trait("AC", "145UC1")]
	public async Task Handle_BatchReadFailsForGood_RecordsNoFailureKind()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.CreateMany(25));
		SecondBatchThrows(new HttpRequestException("BGG answered 401."));

		await Should.ThrowAsync<HttpRequestException>(RunAsync);

		_runs.ShouldHaveSingleItem().Failure.ShouldBeNull();
	}

	[Fact]
	[Trait("AC", "145UC1")]
	public async Task Handle_BggUnavailable_RecordsThatBggWasUnavailable()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.CreateMany(25));
		SecondBatchThrows(new BggUnavailableException("No answer from BGG.", new HttpRequestException()));

		await Should.ThrowAsync<BggUnavailableException>(RunAsync);

		_runs.ShouldHaveSingleItem().Failure.ShouldBe(BggRunFailure.BggUnavailable);
	}

	[Fact]
	[Trait("AC", "145UC1")]
	public async Task Handle_CancelledRun_RecordsThatTheJobsServiceStopped()
	{
		_context.Services.HasDueGames(BggRefreshCandidateDtoFactory.Create());
		using var cancellation = new CancellationTokenSource();
		_context.Clients.BggClientMock
			.Setup(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
			.Callback(cancellation.Cancel)
			.ThrowsAsync(new OperationCanceledException());

		await Should.ThrowAsync<OperationCanceledException>(() => HandleAsync(cancellation.Token));

		_runs.ShouldHaveSingleItem().Failure.ShouldBe(BggRunFailure.JobsServiceStopped);
	}

	private void SecondBatchThrows(Exception error) =>
		_context.Clients.BggClientMock
			.SetupSequence(c => c.GetGameDetailsBatchAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(Enumerable.Range(1, 20).ToDictionary(id => id, id => BggGameDetailsFactory.Create(bggId: id)))
			.ThrowsAsync(error);

	private Task RunAsync() => HandleAsync(TestContext.Current.CancellationToken);

	private Task HandleAsync(CancellationToken cancellationToken) =>
		_context.ServiceProvider.GetRequiredService<RunBggRefreshCommandHandler>()
			.Handle(new RunBggRefreshCommand(), cancellationToken);
}