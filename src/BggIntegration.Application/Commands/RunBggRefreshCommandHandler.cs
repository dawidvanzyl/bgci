using BggIntegration.Application.Abstractions;
using BggIntegration.Application.Exceptions;
using BggIntegration.Application.Models;
using BggIntegration.Domain.Interfaces;
using BggIntegration.Domain.Models;
using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Application.Queries;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BggIntegration.Application.Commands;

public class RunBggRefreshCommandHandler : IRequestHandler<RunBggRefreshCommand>
{
	public const string JobType = "BGG refresh";
	public const string Account = "owner";
	public const int BatchSize = 20;

	private readonly IBggClient _bggClient;
	private readonly IMediator _mediator;
	private readonly IBggRefreshRunLog _log;
	private readonly BggRefreshSettings _settings;
	private readonly TimeProvider _timeProvider;
	private readonly ILogger<RunBggRefreshCommandHandler> _logger;

	public RunBggRefreshCommandHandler(
		IBggClient bggClient,
		IMediator mediator,
		IBggRefreshRunLog log,
		IOptions<BggRefreshSettings> settings,
		TimeProvider timeProvider,
		ILogger<RunBggRefreshCommandHandler> logger)
	{
		_bggClient = bggClient;
		_mediator = mediator;
		_log = log;
		_settings = settings.Value;
		_timeProvider = timeProvider;
		_logger = logger;
	}

	public async Task Handle(RunBggRefreshCommand command, CancellationToken cancellationToken)
	{
		var run = new RefreshRun(_timeProvider.GetUtcNow());

		try
		{
			await RefreshAsync(run, cancellationToken);
		}
		catch (BggUnavailableException ex)
		{
			run.Failure = BggRunFailure.BggUnavailable;
			await RecordAsync(run, BggSyncRunResult.Stopped, $"BGG was unavailable: {ex.Message}");
			throw;
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			run.Failure = BggRunFailure.JobsServiceStopped;
			await RecordAsync(run, BggSyncRunResult.Stopped, "The jobs service stopped during the run.");
			throw;
		}
		catch (Exception ex)
		{
			await RecordAsync(run, BggSyncRunResult.Failed, ex.Message);
			throw;
		}

		await RecordAsync(run, BggSyncRunResult.Succeeded, null);
	}

	private async Task RefreshAsync(RefreshRun run, CancellationToken cancellationToken)
	{
		var candidates = await _mediator.Send(
			new GetGamesDueForBggRefreshQuery(_timeProvider.GetUtcNow().UtcDateTime),
			cancellationToken);
		var candidatesByBggId = candidates.ToLookup(c => c.BggId);
		var batches = candidates.Select(c => c.BggId).Distinct().Chunk(BatchSize).ToList();

		for (var index = 0; index < batches.Count; index++)
		{
			if (index > 0)
			{
				await WaitBetweenBatchesAsync(cancellationToken);
			}

			var details = await _bggClient.GetGameDetailsBatchAsync(batches[index], cancellationToken);
			await ApplyAsync(batches[index].SelectMany(id => candidatesByBggId[id]).ToList(), details, run, cancellationToken);
		}
	}

	private Task WaitBetweenBatchesAsync(CancellationToken cancellationToken) =>
		_settings.BatchDelaySeconds > 0
			? Task.Delay(TimeSpan.FromSeconds(_settings.BatchDelaySeconds), _timeProvider, cancellationToken)
			: Task.CompletedTask;

	private async Task ApplyAsync(
		IReadOnlyList<BggRefreshCandidateDto> batch,
		IReadOnlyDictionary<int, BggGameDetails> details,
		RefreshRun run,
		CancellationToken cancellationToken)
	{
		var refreshes = new List<BggGameRefresh>();
		foreach (var candidate in batch)
		{
			if (details.TryGetValue(candidate.BggId, out var game))
			{
				refreshes.Add(ToRefresh(candidate.GameId, game));
			}
			else if (run.AddFailed(candidate.BggId))
			{
				_logger.LogWarning("BGG refresh: BGG sent no details of bggId {BggId}, skipping.", candidate.BggId);
			}
		}

		if (refreshes.Count == 0)
		{
			return;
		}

		var result = await SaveAsync(refreshes, run, cancellationToken);
		run.Refreshed += result.Refreshed;
		run.Changed += result.Changed;
		foreach (var gameId in result.FailedGameIds)
		{
			run.AddFailed(batch.First(c => c.GameId == gameId).BggId);
		}
	}

	private async Task<RefreshGamesFromBggResult> SaveAsync(
		IReadOnlyList<BggGameRefresh> refreshes,
		RefreshRun run,
		CancellationToken cancellationToken)
	{
		try
		{
			return await _mediator.Send(
				new RefreshGamesFromBggCommand(refreshes, _timeProvider.GetUtcNow().UtcDateTime),
				cancellationToken);
		}
		catch (Exception ex) when (ex is not BggUnavailableException and not OperationCanceledException)
		{
			run.Failure = BggRunFailure.Save;
			throw;
		}
	}

	private static BggGameRefresh ToRefresh(Guid gameId, BggGameDetails details) =>
		new(
			GameId: gameId,
			BggRating: details.AverageRating,
			BggWeight: details.AverageWeight,
			BestPlayerCountMin: details.BestPlayerCountMin,
			BestPlayerCountMax: details.BestPlayerCountMax,
			PlayTimeMinutes: details.PlayTimeMinutes,
			MinPlayTimeMinutes: details.MinPlayTimeMinutes,
			MaxPlayTimeMinutes: details.MaxPlayTimeMinutes,
			MinAge: details.MinAge,
			Description: details.Description,
			Categories: details.Categories,
			Mechanics: details.Mechanics,
			BggRatingCount: details.RatingCount,
			BggRank: details.Rank,
			BggBestPlayerCounts: details.BestPlayerCounts,
			BggCommunityAge: details.CommunityAge);

	private async Task RecordAsync(RefreshRun run, BggSyncRunResult result, string? error)
	{
		var record = new BggRefreshRunRecord(
			JobType,
			Account,
			run.Refreshed,
			run.Changed,
			run.FailedBggIds,
			result,
			error,
			run.StartedAt,
			_timeProvider.GetUtcNow(),
			run.Failure);

		_logger.LogInformation(
			"BGG refresh ended as {Result}: refreshed {Refreshed}, changed {Changed}, failed {Failed}. {Error}",
			result,
			run.Refreshed,
			run.Changed,
			run.FailedBggIds.Count,
			error);

		// A cancelled run must still be recorded, so the write takes no token
		await _log.RecordAsync(record, CancellationToken.None);
	}

	private sealed class RefreshRun
	{
		private readonly List<int> _failedBggIds = [];

		public RefreshRun(DateTimeOffset startedAt)
		{
			StartedAt = startedAt;
		}

		public DateTimeOffset StartedAt { get; }

		public int Refreshed { get; set; }

		public int Changed { get; set; }

		public IReadOnlyList<int> FailedBggIds => _failedBggIds;

		public BggRunFailure? Failure { get; set; }

		public bool AddFailed(int bggId)
		{
			if (_failedBggIds.Contains(bggId))
			{
				return false;
			}

			_failedBggIds.Add(bggId);
			return true;
		}
	}
}