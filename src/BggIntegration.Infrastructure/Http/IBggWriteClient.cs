using BggIntegration.Domain.Models;

namespace BggIntegration.Infrastructure.Http;

public interface IBggWriteClient
{
	Task<long> AddToCollectionAsync(int bggId, string name, CancellationToken cancellationToken = default);

	Task RemoveFromCollectionAsync(long collId, CancellationToken cancellationToken = default);

	Task<long?> FindCollectionItemIdAsync(int bggId, CancellationToken cancellationToken = default);

	/// <summary>Reads my rating and my three poll votes for one game. Either every value is returned or the call throws.</summary>
	Task<BggOwnerValues> ReadOwnerValuesAsync(int bggId, long collId, CancellationToken cancellationToken = default);
}