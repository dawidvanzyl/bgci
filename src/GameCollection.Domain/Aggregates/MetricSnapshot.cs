using GameCollection.Domain.ValueObjects;

namespace GameCollection.Domain.Aggregates;

public sealed record MetricSnapshot(GameId GameId, DateTime TakenAt, BggMetrics Metrics);