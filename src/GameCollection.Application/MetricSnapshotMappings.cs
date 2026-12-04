using GameCollection.Application.DTOs;
using GameCollection.Domain.Aggregates;

namespace GameCollection.Application;

public static class MetricSnapshotMappings
{
	public static MetricSnapshotDto ToDto(this MetricSnapshot snapshot) =>
		new(
			TakenAt: snapshot.TakenAt,
			BggRating: snapshot.Metrics.Rating?.Value,
			BggWeight: snapshot.Metrics.Weight?.Value,
			BggRatingCount: snapshot.Metrics.RatingCount?.Value,
			BggRank: snapshot.Metrics.Rank?.Value
		);
}