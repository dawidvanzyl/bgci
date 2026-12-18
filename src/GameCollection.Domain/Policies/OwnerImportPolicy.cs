using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Domain.Policies;

public static class OwnerImportPolicy
{
	public static bool CanImport(CollectedGame game) =>
		game.IsBggSourced && game.BggStatus == BggStatus.Sent && game.BggCollId is not null;

	/// <summary>
	/// The games to import: the ones the refresh selects, and every game never imported. Never-imported games come first.
	/// </summary>
	public static IReadOnlyList<CollectedGame> SelectDue(IReadOnlyCollection<CollectedGame> games, DateTime now)
	{
		var refreshOrder = BggRefreshPolicy.SelectDue(games, now).Select((game, index) => (game.Id, index)).ToDictionary(x => x.Id, x => x.index);
		return games
			.Where(CanImport)
			.Where(game => game.OwnerValuesImportedAt is null || refreshOrder.ContainsKey(game.Id))
			.OrderBy(game => game.OwnerValuesImportedAt is null ? 0 : 1)
			.ThenBy(game => refreshOrder.GetValueOrDefault(game.Id, int.MaxValue))
			.ThenBy(game => game.AddedAt)
			.ThenBy(game => game.Id.Value)
			.ToList()
			.AsReadOnly();
	}
}
