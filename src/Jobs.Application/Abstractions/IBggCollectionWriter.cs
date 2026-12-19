namespace Jobs.Application.Abstractions;

/// <summary>
/// Port to the BGG collection of one account. Every method throws when BGG fails.
/// </summary>
public interface IBggCollectionWriter
{
	Task<long> AddAsync(string account, int bggId, string name, CancellationToken cancellationToken = default);

	Task RemoveAsync(string account, long collectionItemId, CancellationToken cancellationToken = default);

	Task SetRatingAsync(string account, long collectionItemId, decimal? rating, CancellationToken cancellationToken = default);

	Task SetWeightVoteAsync(string account, int bggId, int? weightVote, CancellationToken cancellationToken = default);

	Task SetAgeVoteAsync(string account, int bggId, int ageVote, int? keepMaximumAge, CancellationToken cancellationToken = default);

	Task<int?> ReadMaximumAgeAsync(string account, int bggId, CancellationToken cancellationToken = default);

	Task ClearAgeVoteAsync(string account, int bggId, int? keepMaximumAge, CancellationToken cancellationToken = default);

	Task<long?> FindCollectionItemIdAsync(string account, int bggId, CancellationToken cancellationToken = default);
}