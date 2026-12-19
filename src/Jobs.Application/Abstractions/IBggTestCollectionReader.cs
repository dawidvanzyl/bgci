namespace Jobs.Application.Abstractions;

public interface IBggTestCollectionReader
{
	Task<IReadOnlyList<long>> ListCollectionItemIdsAsync(int bggId, CancellationToken cancellationToken = default);

	Task<decimal?> ReadRatingAsync(long collectionItemId, CancellationToken cancellationToken = default);

	Task<int?> ReadWeightVoteAsync(int bggId, CancellationToken cancellationToken = default);

	Task<(int? Minimum, int? Maximum)> ReadAgeVotesAsync(int bggId, CancellationToken cancellationToken = default);

	Task PrepareMaximumAgeAsync(int bggId, int maximumAge, CancellationToken cancellationToken = default);

	Task ClearAgePollAsync(int bggId, CancellationToken cancellationToken = default);
}