namespace GameCollection.Infrastructure.Models;

internal class GameRow
{
	public Guid Id { get; set; }
	public string Name { get; set; } = default!;
	public int? Year { get; set; }
	public string? Description { get; set; }
	public int? MinPlayers { get; set; }
	public int? MaxPlayers { get; set; }
	public int? PlayTimeMinutes { get; set; }
	public int? MinPlayTime { get; set; }
	public int? MaxPlayTime { get; set; }
	public decimal? BggRating { get; set; }
	public decimal? BggWeight { get; set; }
	public int? BggRatingCount { get; set; }
	public int? BggRank { get; set; }
	public string[] BggBestPlayerCounts { get; set; } = [];
	public int? BggCommunityAge { get; set; }
	public int? MinAge { get; set; }
	public int? BestPlayerCountMin { get; set; }
	public int? BestPlayerCountMax { get; set; }
	public string? CoverImageUrl { get; set; }
	public string[] Categories { get; set; } = [];
	public string[] Mechanics { get; set; } = [];
	public string[] Designers { get; set; } = [];
	public string[] Artists { get; set; } = [];
	public string[] Publishers { get; set; } = [];
	public string[] Subdomains { get; set; } = [];
	public int? BggId { get; set; }
	public long? BggCollId { get; set; }
	public Guid? ParentGameId { get; set; }
	public string? BggStatus { get; set; }
	public int ExpansionCount { get; set; }
	public DateTime AddedAt { get; set; }
	public DateTime UpdatedAt { get; set; }
	public DateTime? LastRefreshedAt { get; set; }
	public DateTime? LastChangedAt { get; set; }
	public decimal? OwnerRating { get; set; }
	public int? OwnerWeightVote { get; set; }
	public string[] OwnerBestPlayerCounts { get; set; } = [];
	public int? OwnerAgeVote { get; set; }
	public decimal? ImportedOwnerRating { get; set; }
	public int? ImportedOwnerWeightVote { get; set; }
	public string[] ImportedOwnerBestPlayerCounts { get; set; } = [];
	public int? ImportedOwnerAgeVote { get; set; }
	public DateTime? OwnerValuesImportedAt { get; set; }
	public Guid? PendingRatingRequestId { get; set; }
	public string? RatingSendState { get; set; }
	public decimal? RatingKnownOnBgg { get; set; }
	public Guid? PendingWeightRequestId { get; set; }
	public string? WeightSendState { get; set; }
	public int? WeightKnownOnBgg { get; set; }
	public Guid? PendingAgeRequestId { get; set; }
	public string? AgeSendState { get; set; }
	public int? AgeKnownOnBgg { get; set; }
}