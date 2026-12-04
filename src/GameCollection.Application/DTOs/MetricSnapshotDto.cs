namespace GameCollection.Application.DTOs;

public record MetricSnapshotDto(DateTime TakenAt, decimal? BggRating, decimal? BggWeight, int? BggRatingCount, int? BggRank);