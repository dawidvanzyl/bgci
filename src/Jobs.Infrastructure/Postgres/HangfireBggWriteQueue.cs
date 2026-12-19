using GameCollection.Application.Abstractions;
using Hangfire;
using Hangfire.States;
using Jobs.Application.Commands;
using Jobs.Application.Models;
using Jobs.Infrastructure.Jobs;
using Microsoft.Extensions.Logging;

namespace Jobs.Infrastructure.Postgres;

public sealed class HangfireBggWriteQueue : IBggWriteQueue
{
	private readonly PostgresBggWriteRequestRepository _requests;
	private readonly IBackgroundJobClient _jobs;
	private readonly TimeProvider _timeProvider;
	private readonly BggWriteRequestEnqueuer _enqueuer;
	private readonly ILogger<HangfireBggWriteQueue> _logger;

	public HangfireBggWriteQueue(
		PostgresBggWriteRequestRepository requests,
		IBackgroundJobClient jobs,
		TimeProvider timeProvider,
		ILogger<HangfireBggWriteQueue> logger)
	{
		_requests = requests;
		_jobs = jobs;
		_timeProvider = timeProvider;
		_logger = logger;
		_enqueuer = new BggWriteRequestEnqueuer(requests, jobs, timeProvider);
	}

	public Task QueueAddAsync(Guid gameId, int bggId, string name, CancellationToken cancellationToken = default) =>
		QueueAsync(
			BggWriteKind.Add,
			bggId,
			gameId,
			name,
			null,
			null,
			requestId => _jobs.Create<IBggAddJob>(j => j.RunAsync(requestId, null, CancellationToken.None), new EnqueuedState(BggQueue.Name)),
			cancellationToken);

	public async Task QueueRemoveAsync(Guid gameId, int bggId, long? bggCollId, CancellationToken cancellationToken = default)
	{
		var cancelledAttempts = await _requests.CancelUnfinishedAddAsync(
			gameId,
			BggAccounts.Owner,
			RunBggAddCommandHandler.JobType,
			_timeProvider.GetUtcNow(),
			cancellationToken);
		if (cancelledAttempts == 0)
			return;

		await QueueAsync(
			BggWriteKind.Remove,
			bggId,
			gameId,
			string.Empty,
			bggCollId,
			null,
			requestId => _jobs.Create<IBggRemoveJob>(j => j.RunAsync(requestId, null, CancellationToken.None), new EnqueuedState(BggQueue.Name)),
			cancellationToken);
	}

	public async Task QueueRatingAsync(Guid requestId, Guid gameId, int bggId, long? bggCollId, decimal? rating, CancellationToken cancellationToken = default)
	{
		var created = await _enqueuer.EnqueueAsync(
			requestId,
			BggWriteKind.Rating,
			bggId,
			gameId,
			string.Empty,
			bggCollId,
			BggAccounts.Owner,
			$"rating:{gameId}:{requestId}",
			rating,
			null,
			null,
			id => _jobs.Create<IBggRatingJob>(j => j.RunAsync(id, null, CancellationToken.None), new EnqueuedState(BggQueue.Name)),
			cancellationToken);
		if (!created)
			throw new InvalidOperationException($"The rating request {requestId} was not created.");

		await CancelOlderAsync(requestId, gameId, RunBggRatingCommandHandler.JobType);
	}

	public async Task QueueWeightVoteAsync(Guid requestId, Guid gameId, int bggId, int? weightVote, CancellationToken cancellationToken = default)
	{
		var created = await _enqueuer.EnqueueAsync(
			requestId,
			BggWriteKind.Weight,
			bggId,
			gameId,
			string.Empty,
			null,
			BggAccounts.Owner,
			$"weight:{gameId}:{requestId}",
			null,
			weightVote,
			null,
			id => _jobs.Create<IBggWeightVoteJob>(j => j.RunAsync(id, null, CancellationToken.None), new EnqueuedState(BggQueue.Name)),
			cancellationToken);
		if (!created)
			throw new InvalidOperationException($"The weight vote request {requestId} was not created.");

		await CancelOlderAsync(requestId, gameId, RunBggWeightVoteCommandHandler.JobType);
	}

	public async Task QueueAgeVoteAsync(Guid requestId, Guid gameId, int bggId, int? ageVote, CancellationToken cancellationToken = default)
	{
		var created = await _enqueuer.EnqueueAsync(
			requestId,
			BggWriteKind.Age,
			bggId,
			gameId,
			string.Empty,
			null,
			BggAccounts.Owner,
			$"age:{gameId}:{requestId}",
			null,
			null,
			ageVote,
			id => _jobs.Create<IBggAgeVoteJob>(j => j.RunAsync(id, null, CancellationToken.None), new EnqueuedState(BggQueue.Name)),
			cancellationToken);
		if (!created)
			throw new InvalidOperationException($"The age vote request {requestId} was not created.");

		await CancelOlderAsync(requestId, gameId, RunBggAgeVoteCommandHandler.JobType);
	}

	public async Task<bool> RetrySendAsync(OwnerValueSendKind kind, Guid requestId, CancellationToken cancellationToken = default)
	{
		var jobId = await _requests.ReopenAsync(requestId, BggAccounts.Owner, JobTypeOf(kind), _timeProvider.GetUtcNow(), cancellationToken);
		if (jobId is null)
			return false;

		_jobs.ChangeState(jobId, new EnqueuedState(BggQueue.Name), null);
		return true;
	}

	public async Task<OwnerValueCancelOutcome> CancelSendAsync(OwnerValueSendKind kind, Guid requestId, CancellationToken cancellationToken = default)
	{
		var jobId = await _requests.CancelUnsentAsync(requestId, BggAccounts.Owner, JobTypeOf(kind), _timeProvider.GetUtcNow(), cancellationToken);
		if (jobId is not null)
		{
			_jobs.Delete(jobId);
			return OwnerValueCancelOutcome.Cancelled;
		}

		var request = await _requests.GetAsync(requestId, cancellationToken);
		return request is { Kind: BggWriteKind.Age, MaximumAgeRead: true, Status: BggWriteRequestStatus.Queued or BggWriteRequestStatus.Failed }
			? OwnerValueCancelOutcome.MaximumAgeAtRisk
			: OwnerValueCancelOutcome.NothingToCancel;
	}

	public Task<bool> HasUnresolvedRemoveAsync(int bggId, CancellationToken cancellationToken = default) =>
		_requests.HasUnresolvedRemoveAsync(BggAccounts.Owner, bggId, cancellationToken);

	public Task<IReadOnlyList<int>> GetPendingRemoveBggIdsAsync(CancellationToken cancellationToken = default) =>
		_requests.GetPendingRemoveBggIdsAsync(BggAccounts.Owner, cancellationToken);

	private static string JobTypeOf(OwnerValueSendKind kind) => kind switch
	{
		OwnerValueSendKind.Rating => RunBggRatingCommandHandler.JobType,
		OwnerValueSendKind.Weight => RunBggWeightVoteCommandHandler.JobType,
		OwnerValueSendKind.Age => RunBggAgeVoteCommandHandler.JobType,
		_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
	};

	private async Task CancelOlderAsync(Guid requestId, Guid gameId, string jobType)
	{
		try
		{
			await _requests.CancelOlderUnsentAsync(requestId, jobType, _timeProvider.GetUtcNow(), CancellationToken.None);
		}
		catch (Exception ex)
		{
			// The new request is already queued, so a caller that cancelled must not see a failure that restores the old value. It runs after the older ones, so the newest value is still the last one written to BGG.
			_logger.LogWarning(ex, "The older {JobType} requests of game {GameId} were not cancelled after request {RequestId} was queued.", jobType, gameId, requestId);
		}
	}

	private async Task QueueAsync(
		BggWriteKind kind,
		int bggId,
		Guid gameId,
		string name,
		long? collectionItemId,
		decimal? rating,
		Func<Guid, string> createJob,
		CancellationToken cancellationToken)
	{
		await _enqueuer.EnqueueAsync(
			Guid.NewGuid(),
			kind,
			bggId,
			gameId,
			name,
			collectionItemId,
			BggAccounts.Owner,
			$"{kind.ToString().ToLowerInvariant()}:{gameId}",
			rating,
			null,
			null,
			createJob,
			cancellationToken);
	}
}