using BggIntegration.Domain.Models;

namespace BggIntegration.Domain.Interfaces;

public interface IBggClient
{
	Task<IReadOnlyList<BggSearchResult>> SearchAsync(string query, CancellationToken cancellationToken = default);

	Task<BggGameDetails?> GetGameDetailsAsync(int bggId, CancellationToken cancellationToken = default);

	/// <summary>Reads up to 20 games in one call. A game that BGG leaves out has no entry.</summary>
	Task<IReadOnlyDictionary<int, BggGameDetails>> GetGameDetailsBatchAsync(IReadOnlyCollection<int> bggIds, CancellationToken cancellationToken = default);

	Task<IReadOnlyList<BggCollectionItem>> GetCollectionAsync(string username, CancellationToken cancellationToken = default);

	Task<IReadOnlyList<BggCollectionItem>> GetExpansionCollectionAsync(string username, CancellationToken cancellationToken = default);

	Task<IReadOnlyList<BggSearchResult>> GetExpansionsForGameAsync(int bggId, CancellationToken cancellationToken = default);
}