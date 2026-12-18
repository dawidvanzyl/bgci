namespace BggIntegration.Domain.Models;

public record BggGameDetails(
	int BggId,
	string Name,
	int? Year,
	string? Description,
	int? MinPlayers,
	int? MaxPlayers,
	int? PlayTimeMinutes,
	int? MinPlayTimeMinutes,
	int? MaxPlayTimeMinutes,
	decimal? AverageRating,
	decimal? AverageWeight,
	int? MinAge,
	int? BestPlayerCountMin,
	int? BestPlayerCountMax,
	string? ThumbnailUrl,
	string? ImageUrl,
	List<string> Categories,
	List<string> Mechanics,
	List<string> Designers,
	List<string> Artists,
	List<string> Publishers,
	List<string> Subdomains,
	IReadOnlyList<int> ParentBggIds,  // bggIds of base games this item is an expansion of (inbound links)
	int? RatingCount,
	int? Rank,
	List<string> BestPlayerCounts,
	int? CommunityAge
);