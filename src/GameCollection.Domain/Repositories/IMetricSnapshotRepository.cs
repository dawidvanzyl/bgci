using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Domain.Repositories;

public interface IMetricSnapshotRepository
{
	Task AddAsync(IReadOnlyCollection<MetricSnapshot> snapshots, CancellationToken cancellationToken = default);

	Task<IReadOnlyList<MetricSnapshot>> GetByGameIdAsync(GameId gameId, CancellationToken cancellationToken = default);
}