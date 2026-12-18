namespace GameCollection.Application.DTOs;

public sealed record OwnerValuesDto(decimal? Rating, int? WeightVote, List<string> BestPlayerCounts, int? AgeVote);
