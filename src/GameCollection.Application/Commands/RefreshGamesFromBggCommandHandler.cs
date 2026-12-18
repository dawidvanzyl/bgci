using GameCollection.Application.DTOs;
using GameCollection.Domain.Aggregates;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;

namespace GameCollection.Application.Commands;

public class RefreshGamesFromBggCommandHandler : IRequestHandler<RefreshGamesFromBggCommand, RefreshGamesFromBggResult>
{
	private readonly ICollectedGameRepository _repository;
	private readonly IMetricSnapshotRepository _snapshots;
	private readonly ILogger<RefreshGamesFromBggCommandHandler> _logger;

	public RefreshGamesFromBggCommandHandler(
		ICollectedGameRepository repository,
		IMetricSnapshotRepository snapshots,
		ILogger<RefreshGamesFromBggCommandHandler> logger)
	{
		_repository = repository;
		_snapshots = snapshots;
		_logger = logger;
	}

	public async Task<RefreshGamesFromBggResult> Handle(RefreshGamesFromBggCommand request, CancellationToken cancellationToken)
	{
		var ids = request.Games.Select(g => GameId.From(g.GameId)).ToList();
		var stored = (await _repository.GetByIdsAsync(ids, cancellationToken)).ToDictionary(g => g.Id.Value);
		var changed = new List<CollectedGame>();
		var unchanged = new List<GameId>();
		var failed = new List<Guid>();
		var snapshots = new List<MetricSnapshot>();

		foreach (var refresh in request.Games)
		{
			// A game deleted since it was selected has nothing to refresh
			if (!stored.TryGetValue(refresh.GameId, out var game))
			{
				continue;
			}

			try
			{
				var metricsBefore = game.Metrics;
				if (Apply(game, refresh, request.RefreshedAt))
				{
					changed.Add(game);
					if (game.Metrics != metricsBefore)
					{
						snapshots.Add(game.TakeMetricSnapshot(request.RefreshedAt));
					}
				}
				else
				{
					unchanged.Add(game.Id);
				}
			}
			catch (ArgumentException ex)
			{
				// One game that cannot be applied must not stop the others. The result lists it.
				_logger.LogWarning(ex, "BGG refresh: could not apply the values of game {GameId}, skipping.", refresh.GameId);
				failed.Add(refresh.GameId);
			}
		}

		foreach (var game in changed)
		{
			await _repository.UpdateRefreshedAsync(game, cancellationToken);
		}

		if (snapshots.Count > 0)
		{
			await _snapshots.AddAsync(snapshots, cancellationToken);
		}

		if (unchanged.Count > 0)
		{
			await _repository.MarkRefreshedAsync(unchanged, request.RefreshedAt, cancellationToken);
		}

		return new RefreshGamesFromBggResult(changed.Count + unchanged.Count, changed.Count, failed.AsReadOnly());
	}

	private static bool Apply(CollectedGame game, BggGameRefresh refresh, DateTime refreshedAt) =>
		game.RefreshFromBgg(
			bggRating: refresh.BggRating.HasValue ? new BggRating(refresh.BggRating.Value) : null,
			bggWeight: refresh.BggWeight.HasValue ? new BggWeight(refresh.BggWeight.Value) : null,
			bestPlayerCountMin: refresh.BestPlayerCountMin,
			bestPlayerCountMax: refresh.BestPlayerCountMax,
			playTime: refresh.PlayTimeMinutes.HasValue ? new PlayTime(refresh.PlayTimeMinutes.Value) : null,
			minPlayTimeMinutes: refresh.MinPlayTimeMinutes,
			maxPlayTimeMinutes: refresh.MaxPlayTimeMinutes,
			minAge: refresh.MinAge,
			description: refresh.Description,
			categories: refresh.Categories,
			mechanics: refresh.Mechanics,
			bggRatingCount: refresh.BggRatingCount.HasValue ? new BggRatingCount(refresh.BggRatingCount.Value) : null,
			bggRank: refresh.BggRank.HasValue ? new BggRank(refresh.BggRank.Value) : null,
			bggBestPlayerCounts: refresh.BggBestPlayerCounts,
			bggCommunityAge: refresh.BggCommunityAge,
			refreshedAt: refreshedAt);
}