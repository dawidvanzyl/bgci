using BggIntegration.Domain.Models;

namespace BggIntegration.Infrastructure.Http;

public interface IBggWriteClient
{
	Task<long> AddToCollectionAsync(int bggId, string name, CancellationToken cancellationToken = default);

	Task RemoveFromCollectionAsync(long collId, CancellationToken cancellationToken = default);

	/// <summary>Sets my rating on a collection item, or clears it when <paramref name="rating"/> is null. BGG stores a value it should refuse, so a rating other than 1 to 10 in steps of 0.5 throws before any call.</summary>
	Task SetRatingAsync(long collId, decimal? rating, CancellationToken cancellationToken = default);

	/// <summary>Reads my rating of a collection item. It is null when there is none.</summary>
	Task<decimal?> ReadRatingAsync(long collId, CancellationToken cancellationToken = default);

	Task<long?> FindCollectionItemIdAsync(int bggId, CancellationToken cancellationToken = default);

	/// <summary>Reads my rating and my three poll votes for one game. Either every value is returned or the call throws.</summary>
	Task<BggOwnerValues> ReadOwnerValuesAsync(int bggId, long collId, CancellationToken cancellationToken = default);
}