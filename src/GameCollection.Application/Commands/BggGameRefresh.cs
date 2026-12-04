namespace GameCollection.Application.Commands;

/// <summary>
/// The values that BGG reports for one stored game.
/// </summary>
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
	IReadOnlyList<string> Mechanics);