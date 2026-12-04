using BggIntegration.Application.Abstractions;
using BggIntegration.Application.Models;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Hangfire.Storage.Monitoring;
using Jobs.Infrastructure.Jobs;

namespace Jobs.Infrastructure.Postgres;

public sealed class HangfireBggSyncJobStates : IBggSyncJobStates
{
	private const int _pageSize = 500;

	private readonly JobStorage _jobStorage;

	public HangfireBggSyncJobStates(JobStorage jobStorage)
	{
		_jobStorage = jobStorage;
	}

	public Task<BggSyncActiveJob?> GetActiveAsync(CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		var monitoring = _jobStorage.GetMonitoringApi();

		// The lists are read in the order a job moves through them, so a job that moves between two reads is still found
		var enqueued = Find(
			from => monitoring.EnqueuedJobs(BggQueue.Name, from, _pageSize),
			dto => dto.InEnqueuedState ? dto.Job : null);

		// A job the worker has taken but not yet moved to Processing is in neither other list. A job that has
		// left Processing can stay in this one for a moment, so only a job that is still enqueued counts.
		var fetched = Find(
			from => monitoring.FetchedJobs(BggQueue.Name, from, _pageSize),
			dto => dto.State == EnqueuedState.StateName ? dto.Job : null);

		var processing = Find(
			from => monitoring.ProcessingJobs(from, _pageSize),
			dto => dto.InProcessingState ? dto.Job : null);

		var active = processing is { } running
			? new BggSyncActiveJob(BggSyncRunState.Running, TriggerOf(running.Job), ToUtc(running.Dto.StartedAt))
			: (fetched?.Job ?? enqueued?.Job) is { } queued
			? new BggSyncActiveJob(BggSyncRunState.Queued, TriggerOf(queued), null)
			: null;
		return Task.FromResult(active);
	}

	// A job whose type this process cannot load has no Job, so the match must accept null
	private static (TDto Dto, Job Job)? Find<TDto>(
		Func<int, IEnumerable<KeyValuePair<string, TDto>>> readPage,
		Func<TDto, Job?> jobOf)
	{
		for (var from = 0; ; from += _pageSize)
		{
			var page = readPage(from).ToList();
			foreach (var (_, dto) in page)
			{
				if (jobOf(dto) is { } job && job.Type == typeof(IBggSyncJob))
				{
					return (dto, job);
				}
			}

			if (page.Count < _pageSize)
			{
				return null;
			}
		}
	}

	private static BggSyncTrigger TriggerOf(Job job) => (BggSyncTrigger)job.Args[0];

	private static DateTimeOffset? ToUtc(DateTime? value) =>
		value is { } at ? new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc)) : null;
}