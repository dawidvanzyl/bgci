namespace GameCollection.Application.Commands;

public sealed record BggGameRefresh(
	Guid GameId,
	decimal? BggRating,
	decimal? BggWeight,
	int? BestPlayerCountMin,
	int? BestPlayerCountMax,
	int? PlayTimeMinutes,
	int? MinPlayTimeMinutes,
	int? MaxPlayTimeMinutes,
	int? MinAge,
	string? Description,
	IReadOnlyList<string> Categories,
	IReadOnlyList<string> Mechanics,
	int? BggRatingCount,
	int? BggRank,
	IReadOnlyList<string> BggBestPlayerCounts,
	int? BggCommunityAge);