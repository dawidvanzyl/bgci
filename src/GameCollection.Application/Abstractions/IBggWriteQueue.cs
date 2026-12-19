namespace GameCollection.Application.Abstractions;

/// <summary>
/// Anti-Corruption Layer: abstracts the queue of BGG collection writes so that
/// GameCollection.Application does not depend on the jobs service directly.
/// It also reads the state of the queue: the BGG ids that have a remove not yet finished.
/// The implementation creates the write request and its job together or not at all,
/// and throws when it cannot.
/// <see cref="QueueRemoveAsync"/> cancels the unfinished add of the same game, and queues a remove
/// only when that add may have reached BGG.
/// <see cref="QueueRatingAsync"/> queues the new request first and then cancels the older unsent rating
/// requests of the game. When it throws, nothing was queued and nothing was cancelled.
/// <see cref="QueueWeightVoteAsync"/> does the same for the weight votes of the game, and
/// <see cref="QueueAgeVoteAsync"/> for the age votes of the game.
/// <see cref="CancelSendAsync"/> does not cancel an age request whose maximum age was recorded:
/// it returns <see cref="OwnerValueCancelOutcome.MaximumAgeAtRisk"/>.
/// </summary>
public interface IBggWriteQueue
{
	Task QueueAddAsync(Guid gameId, int bggId, string name, CancellationToken cancellationToken = default);

	Task QueueRemoveAsync(Guid gameId, int bggId, long? bggCollId, CancellationToken cancellationToken = default);

	Task QueueRatingAsync(Guid requestId, Guid gameId, int bggId, long? bggCollId, decimal? rating, CancellationToken cancellationToken = default);

	Task QueueWeightVoteAsync(Guid requestId, Guid gameId, int bggId, int? weightVote, CancellationToken cancellationToken = default);

	Task QueueAgeVoteAsync(Guid requestId, Guid gameId, int bggId, int? ageVote, CancellationToken cancellationToken = default);

	Task<bool> RetrySendAsync(OwnerValueSendKind kind, Guid requestId, CancellationToken cancellationToken = default);

	Task<OwnerValueCancelOutcome> CancelSendAsync(OwnerValueSendKind kind, Guid requestId, CancellationToken cancellationToken = default);

	Task<IReadOnlyList<int>> GetPendingRemoveBggIdsAsync(CancellationToken cancellationToken = default);

	Task<bool> HasUnresolvedRemoveAsync(int bggId, CancellationToken cancellationToken = default);
}