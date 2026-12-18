using Hangfire;
using Hangfire.States;
using Jobs.Application.Abstractions;
using Jobs.Infrastructure.Jobs;

namespace Jobs.Infrastructure.Postgres;

public sealed class HangfireBggOwnerImportQueue : IBggOwnerImportQueue
{
	private readonly IBackgroundJobClient _jobs;

	public HangfireBggOwnerImportQueue(IBackgroundJobClient jobs)
	{
		_jobs = jobs;
	}

	public Task QueueImportAsync(Guid gameId, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		_jobs.Create<IBggOwnerImportJob>(
			job => job.RunAsync(gameId, null, CancellationToken.None),
			new EnqueuedState(BggQueue.Name));
		return Task.CompletedTask;
	}
}
