namespace BggIntegration.Domain.Models;

public record BggOwnerValues(decimal? Rating, int? WeightVote, List<string> BestPlayerCounts, int? AgeVote);
