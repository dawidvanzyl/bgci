using GameCollection.Application.Commands;
using GameCollection.Domain.Aggregates;

namespace GameCollection.Testing.Factories;

/// <summary>
/// Builds a <see cref="BggGameRefresh"/>. Tests change only the values that matter, with a <c>with</c> expression.
/// </summary>
public static class BggGameRefreshFactory
{
	/// <summary>The answer in which BGG reports the stored values of <paramref name="game"/>.</summary>
	public static BggGameRefresh SameAs(CollectedGame game)
	{
		return new BggGameRefresh(
			GameId: game.Id.Value,
			BggRating: game.BggRating?.Value,
			BggWeight: game.BggWeight?.Value,
			BestPlayerCountMin: game.BestPlayerCountMin,
			BestPlayerCountMax: game.BestPlayerCountMax,
			PlayTimeMinutes: game.PlayTime?.Minutes,
			MinPlayTimeMinutes: game.MinPlayTimeMinutes,
			MaxPlayTimeMinutes: game.MaxPlayTimeMinutes,
			MinAge: game.MinAge,
			Description: game.Description,
			Categories: game.Categories.ToList(),
			Mechanics: game.Mechanics.ToList(),
			BggRatingCount: game.BggRatingCount?.Value,
			BggRank: game.BggRank?.Value,
			BggBestPlayerCounts: game.BggBestPlayerCounts.ToList(),
			BggCommunityAge: game.BggCommunityAge);
	}
}