using System.ComponentModel.DataAnnotations;

namespace Api.Requests;

public record AddGameFromBggRequest(
	string Name,
	int? Year,
	string? Description,
	int? MinPlayers,
	int? MaxPlayers,
	int? PlayTimeMinutes,
	int? MinPlayTimeMinutes,
	int? MaxPlayTimeMinutes,
	decimal? BggRating,
	decimal? BggWeight,
	int? MinAge,
	int? BestPlayerCountMin,
	int? BestPlayerCountMax,
	string? CoverImageUrl,
	List<string>? Categories,
	List<string>? Mechanics,
	List<string>? Designers,
	List<string>? Artists,
	List<string>? Publishers,
	List<string>? Subdomains,
	int BggId,
	Guid? ParentGameId = null,
	int? BggRatingCount = null,
	int? BggRank = null,
	List<string>? BggBestPlayerCounts = null,
	[Range(1, int.MaxValue)] int? BggCommunityAge = null
);