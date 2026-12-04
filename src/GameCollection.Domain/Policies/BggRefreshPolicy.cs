using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Domain.Policies;

/// <summary>
/// Decides which stored BGG games a refresh reads, and in what order.
/// </summary>
public static class BggRefreshPolicy
{
	public const int RecentYears = 2;
	public const int RecentIntervalDays = 7;
	public const int MaximumIntervalDays = 30;

	public static bool IsDue(int? year, DateTime? lastRefreshedAt, DateTime now)
	{
		if (lastRefreshedAt is null)
		{
			return true;
		}

		var interval = year >= now.Year - RecentYears ? RecentIntervalDays : MaximumIntervalDays;

		// Whole calendar days, so that a daily run that ends a few seconds late does not slip a day
		return (now.Date - lastRefreshedAt.Value.Date).Days >= interval;
	}

	/// <summary>
	/// The due games, stalest first. The stored expansions of a due game follow it, whether or not they are due.
	/// </summary>
	public static IReadOnlyList<CollectedGame> SelectDue(IEnumerable<CollectedGame> games, DateTime now)
	{
		var bggGames = games.Where(g => g.IsBggSourced).ToList();
		var due = bggGames
			.Where(g => IsDue(g.Year, g.LastRefreshedAt, now))
			.OrderBy(g => g.LastRefreshedAt.HasValue)
			.ThenBy(g => g.LastRefreshedAt)
			.ThenBy(g => g.AddedAt)
			.ThenBy(g => g.Id.Value)
			.ToList();
		var dueIds = due.Select(g => g.Id).ToHashSet();
		var expansionsNotDue = bggGames
			.Where(g => g.ParentGameId is not null && !dueIds.Contains(g.Id))
			.OrderBy(g => g.AddedAt)
			.ThenBy(g => g.Id.Value)
			.ToLookup(g => g.ParentGameId!);

		var selected = new List<CollectedGame>();
		foreach (var game in due)
		{
			AddWithExpansions(game, expansionsNotDue, selected);
		}

		return selected.AsReadOnly();
	}

	private static void AddWithExpansions(
		CollectedGame game,
		ILookup<GameId, CollectedGame> expansionsNotDue,
		List<CollectedGame> selected)
	{
		selected.Add(game);
		foreach (var expansion in expansionsNotDue[game.Id])
		{
			AddWithExpansions(expansion, expansionsNotDue, selected);
		}
	}
}