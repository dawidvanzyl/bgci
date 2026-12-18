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

public class RunBggSyncCommandHandler : IRequestHandler<RunBggSyncCommand>
{
	public const string JobType = "BGG sync";
	public const string Account = "owner";

	private readonly IBggClient _bggClient;
	private readonly IMediator _mediator;
	private readonly IBggSyncRunLog _log;
	private readonly BggSettings _settings;
	private readonly TimeProvider _timeProvider;
	private readonly ILogger<RunBggSyncCommandHandler> _logger;

	public RunBggSyncCommandHandler(
		IBggClient bggClient,
		IMediator mediator,
		IBggSyncRunLog log,
		IOptions<BggSettings> settings,
		TimeProvider timeProvider,
		ILogger<RunBggSyncCommandHandler> logger)
	{
		_bggClient = bggClient;
		_mediator = mediator;
		_log = log;
		_settings = settings.Value;
		_timeProvider = timeProvider;
		_logger = logger;
	}

	public async Task Handle(RunBggSyncCommand command, CancellationToken cancellationToken)
	{
		var run = new SyncRun(command.Trigger, _timeProvider.GetUtcNow());
		if (string.IsNullOrWhiteSpace(_settings.Username))
		{
			await RecordAsync(run, BggSyncRunResult.Failed, "No BGG username is configured.");
			return;
		}

		try
		{
			await SyncAsync(_settings.Username, run, cancellationToken);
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

	private async Task SyncAsync(string username, SyncRun run, CancellationToken cancellationToken)
	{
		var localByBggId = await GetLocalBggGamesAsync(cancellationToken);
		var pendingRemoveBggIds = (await _mediator.Send(new GetPendingBggRemovesQuery(), cancellationToken)).ToHashSet();

		var collectionById = (await ReadCollectionAsync(() => _bggClient.GetCollectionAsync(username, cancellationToken), run))
			.ToDictionary(item => item.BggId);
		var expansionsById = (await ReadCollectionAsync(() => _bggClient.GetExpansionCollectionAsync(username, cancellationToken), run))
			.ToDictionary(item => item.BggId);

		var baseIdsToAdd = collectionById.Keys.Except(localByBggId.Keys).Except(pendingRemoveBggIds).ToList();
		var expansionIdsToAdd = expansionsById.Keys.Except(localByBggId.Keys).Except(pendingRemoveBggIds).ToList();
		var gamesToDelete = localByBggId
			.Where(entry => entry.Value.BggStatus == BggStatusNames.Sent)
			.Where(entry => !collectionById.ContainsKey(entry.Key) && !expansionsById.ContainsKey(entry.Key))
			.Select(entry => entry.Value)
			.ToList();

		foreach (var bggId in baseIdsToAdd)
		{
			await SkipOnFailureAsync(bggId, run, () => AddBaseGameAsync(collectionById[bggId], run, cancellationToken));
		}

		if (expansionIdsToAdd.Count > 0)
		{
			// Read again so that an expansion finds a parent that this run added
			var parentsByBggId = await GetLocalBggGamesAsync(cancellationToken);
			foreach (var bggId in expansionIdsToAdd)
			{
				await SkipOnFailureAsync(bggId, run, () => AddExpansionAsync(expansionsById[bggId], parentsByBggId, run, cancellationToken));
			}
		}

		foreach (var game in gamesToDelete)
		{
			await SkipOnFailureAsync(game.BggId!.Value, run, async () =>
			{
				await _mediator.Send(new DeleteGameCommand(game.Id, SkipBggWrite: true), cancellationToken);
				run.Removed++;
			});
		}
	}

	private static async Task<IReadOnlyList<BggCollectionItem>> ReadCollectionAsync(
		Func<Task<IReadOnlyList<BggCollectionItem>>> read,
		SyncRun run)
	{
		try
		{
			return await read();
		}
		catch (Exception ex) when (ex is not BggUnavailableException and not OperationCanceledException)
		{
			run.Failure = BggRunFailure.CollectionRead;
			throw;
		}
	}

	private async Task<Dictionary<int, CollectedGameDto>> GetLocalBggGamesAsync(CancellationToken cancellationToken)
	{
		var games = await _mediator.Send(new GetAllGamesQuery(), cancellationToken);
		return games.Where(g => g.BggId.HasValue).ToDictionary(g => g.BggId!.Value);
	}

	private async Task SkipOnFailureAsync(int bggId, SyncRun run, Func<Task> change)
	{
		try
		{
			await change();
		}
		catch (Exception ex) when (ex is not BggUnavailableException and not OperationCanceledException)
		{
			// One game that cannot be changed must not stop the others. The run record lists it.
			_logger.LogWarning(ex, "BGG sync: failed to change bggId {BggId}, skipping.", bggId);
			run.FailedBggIds.Add(bggId);
		}
	}

	private async Task AddBaseGameAsync(BggCollectionItem item, SyncRun run, CancellationToken cancellationToken)
	{
		var details = await GetDetailsAsync(item.BggId, run, cancellationToken);
		if (details is null)
		{
			return;
		}

		await AddAsync(details, item.CollId, null, run, cancellationToken);
	}

	private async Task AddExpansionAsync(
		BggCollectionItem item,
		Dictionary<int, CollectedGameDto> parentsByBggId,
		SyncRun run,
		CancellationToken cancellationToken)
	{
		var details = await GetDetailsAsync(item.BggId, run, cancellationToken);
		if (details is null)
		{
			return;
		}

		var parent = details.ParentBggIds
			.Where(parentsByBggId.ContainsKey)
			.Select(id => parentsByBggId[id])
			.FirstOrDefault();
		if (parent is null)
		{
			_logger.LogWarning("BGG sync: expansion bggId {BggId} has no parent game in the collection, skipping.", item.BggId);
			return;
		}

		await AddAsync(details, item.CollId, parent.Id, run, cancellationToken);
	}

	private async Task<BggGameDetails?> GetDetailsAsync(int bggId, SyncRun run, CancellationToken cancellationToken)
	{
		var details = await _bggClient.GetGameDetailsAsync(bggId, cancellationToken);
		if (details is null)
		{
			_logger.LogWarning("BGG sync: could not read the details of bggId {BggId}, skipping.", bggId);
			run.FailedBggIds.Add(bggId);
		}

		return details;
	}

	private async Task AddAsync(
		BggGameDetails details,
		long? collId,
		Guid? parentGameId,
		SyncRun run,
		CancellationToken cancellationToken)
	{
		var command = new AddGameFromBggCommand(
			Name: details.Name,
			Year: details.Year,
			Description: details.Description,
			MinPlayers: details.MinPlayers,
			MaxPlayers: details.MaxPlayers,
			PlayTimeMinutes: details.PlayTimeMinutes,
			MinPlayTimeMinutes: details.MinPlayTimeMinutes,
			MaxPlayTimeMinutes: details.MaxPlayTimeMinutes,
			BggRating: details.AverageRating,
			BggWeight: details.AverageWeight,
			MinAge: details.MinAge,
			BestPlayerCountMin: details.BestPlayerCountMin,
			BestPlayerCountMax: details.BestPlayerCountMax,
			CoverImageUrl: details.ImageUrl ?? details.ThumbnailUrl,
			Categories: details.Categories.ToList(),
			Mechanics: details.Mechanics.ToList(),
			Designers: details.Designers.ToList(),
			Artists: details.Artists.ToList(),
			Publishers: details.Publishers.ToList(),
			Subdomains: details.Subdomains.ToList(),
			BggId: details.BggId,
			BggCollId: collId,
			SkipBggWrite: true,
			ParentGameId: parentGameId,
			BggRatingCount: details.RatingCount,
			BggRank: details.Rank,
			BggBestPlayerCounts: details.BestPlayerCounts.ToList(),
			BggCommunityAge: details.CommunityAge);

		await _mediator.Send(command, cancellationToken);
		run.Added++;
	}

	private async Task RecordAsync(SyncRun run, BggSyncRunResult result, string? error)
	{
		var record = new BggSyncRunRecord(
			JobType,
			Account,
			run.Trigger,
			run.Added,
			run.Removed,
			run.FailedBggIds,
			result,
			error,
			run.StartedAt,
			_timeProvider.GetUtcNow(),
			run.Failure);

		_logger.LogInformation(
			"BGG sync ended as {Result}: added {Added}, removed {Removed}. {Error}",
			result,
			run.Added,
			run.Removed,
			error);

		// A cancelled run must still be recorded, so the write takes no token
		await _log.RecordAsync(record, CancellationToken.None);
	}

	private sealed class SyncRun
	{
		public SyncRun(BggSyncTrigger trigger, DateTimeOffset startedAt)
		{
			Trigger = trigger;
			StartedAt = startedAt;
		}

		public BggSyncTrigger Trigger { get; }

		public DateTimeOffset StartedAt { get; }

		public int Added { get; set; }

		public int Removed { get; set; }

		public List<int> FailedBggIds { get; } = [];

		public BggRunFailure? Failure { get; set; }
	}
}