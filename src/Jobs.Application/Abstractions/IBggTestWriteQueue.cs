namespace Jobs.Application.Abstractions;

/// <summary>
/// Queues BGG writes for the test account only. It takes no account, so the live test cannot name another one.
/// </summary>
public interface IBggTestWriteQueue
{
	Task<Guid> QueueAddAsync(int bggId, string name, CancellationToken cancellationToken = default);

	Task<Guid> QueueRemoveAsync(int bggId, long collectionItemId, CancellationToken cancellationToken = default);

	Task<Guid> QueueRatingAsync(int bggId, long collectionItemId, decimal? rating, CancellationToken cancellationToken = default);

	Task<Guid> QueueWeightVoteAsync(int bggId, int? weightVote, CancellationToken cancellationToken = default);

	Task<Guid> QueueAgeVoteAsync(int bggId, int? ageVote, CancellationToken cancellationToken = default);

	Task<bool> CancelAgeVoteAsync(Guid requestId, CancellationToken cancellationToken = default);

	Task<bool> CancelWeightVoteAsync(Guid requestId, CancellationToken cancellationToken = default);

	Task<bool> CancelAsync(Guid requestId, CancellationToken cancellationToken = default);
}