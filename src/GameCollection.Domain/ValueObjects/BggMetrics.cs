namespace GameCollection.Domain.ValueObjects;

public record BggMetrics(BggRating? Rating, BggWeight? Weight, BggRatingCount? RatingCount, BggRank? Rank);