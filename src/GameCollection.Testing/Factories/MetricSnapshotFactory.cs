using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Testing.Factories;

public static class MetricSnapshotFactory
{
	public static MetricSnapshot Create(
		GameId? gameId = null,
		DateTime? takenAt = null,
		decimal? bggRating = 7.1m,
		decimal? bggWeight = 2.3m,
		int? ratingCount = 52900,
		int? rank = 512)
	{
		return new MetricSnapshot(
			gameId ?? GameId.New(),
			takenAt ?? new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
			new BggMetrics(
				bggRating is not null ? new BggRating(bggRating.Value) : null,
				bggWeight is not null ? new BggWeight(bggWeight.Value) : null,
				ratingCount is not null ? new BggRatingCount(ratingCount.Value) : null,
				rank is not null ? new BggRank(rank.Value) : null));
	}
}