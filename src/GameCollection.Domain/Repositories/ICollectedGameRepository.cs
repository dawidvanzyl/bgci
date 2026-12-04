using GameCollection.Domain.Aggregates;
using GameCollection.Domain.ValueObjects;

namespace GameCollection.Domain.Repositories;

public interface ICollectedGameRepository
{
	Task<CollectedGame?> GetByIdAsync(GameId id, CancellationToken cancellationToken = default);

	Task<IReadOnlyList<CollectedGame>> GetAllAsync(CancellationToken cancellationToken = default);

	Task<IReadOnlyList<CollectedGame>> GetByIdsAsync(IReadOnlyCollection<GameId> ids, CancellationToken cancellationToken = default);

	Task AddAsync(CollectedGame game, CancellationToken cancellationToken = default);

	Task UpdateAsync(CollectedGame game, CancellationToken cancellationToken = default);

	Task UpdateBggStatusAsync(CollectedGame game, CancellationToken cancellationToken = default);

	/// <summary>Writes the values that a BGG refresh changes, and the refresh times, of one game.</summary>
	Task UpdateRefreshedAsync(CollectedGame game, CancellationToken cancellationToken = default);

	/// <summary>Moves only the last-refresh time of the given games.</summary>
	Task MarkRefreshedAsync(IReadOnlyCollection<GameId> ids, DateTime refreshedAt, CancellationToken cancellationToken = default);

	Task DeleteAsync(GameId id, CancellationToken cancellationToken = default);
}