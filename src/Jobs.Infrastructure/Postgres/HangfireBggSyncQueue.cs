using BggIntegration.Application.Abstractions;
using BggIntegration.Application.Models;
using Hangfire;
using Hangfire.States;
using Jobs.Infrastructure.Jobs;

namespace Jobs.Infrastructure.Postgres;

public sealed class HangfireBggSyncQueue : IBggSyncQueue
{
	private readonly IBackgroundJobClient _jobs;

	public HangfireBggSyncQueue(IBackgroundJobClient jobs)
	{
		_jobs = jobs;
	}

	public Task QueueManualSyncAsync(CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		_jobs.Create<IBggSyncJob>(
			job => job.RunAsync(BggSyncTrigger.Manual, null, CancellationToken.None),
			new EnqueuedState(BggQueue.Name));
		return Task.CompletedTask;
	}
}