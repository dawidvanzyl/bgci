namespace Jobs.Application.Abstractions;

public interface IBggTestCollectionReader
{
	Task<IReadOnlyList<long>> ListCollectionItemIdsAsync(int bggId, CancellationToken cancellationToken = default);

	Task<decimal?> ReadRatingAsync(long collectionItemId, CancellationToken cancellationToken = default);

	Task<int?> ReadWeightVoteAsync(int bggId, CancellationToken cancellationToken = default);
}