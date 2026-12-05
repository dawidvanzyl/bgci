using BggIntegration.Application.Abstractions;
using BggIntegration.Application.Models;
using Hangfire;
using Hangfire.Storage;

namespace Jobs.Infrastructure.Postgres;

public sealed class HangfireBggJobSchedule : IBggJobSchedule
{
	private readonly JobStorage _jobStorage;

	public HangfireBggJobSchedule(JobStorage jobStorage)
	{
		_jobStorage = jobStorage;
	}

	public Task<BggJobNextRuns> GetNextRunsAsync(CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		using var connection = _jobStorage.GetConnection();
		var jobs = connection.GetRecurringJobs([BggRecurringJobs.SyncJobId, BggRecurringJobs.RefreshJobId]);
		return Task.FromResult(new BggJobNextRuns(
			NextRunOf(jobs, BggRecurringJobs.SyncJobId),
			NextRunOf(jobs, BggRecurringJobs.RefreshJobId)));
	}

	private static DateTimeOffset? NextRunOf(IEnumerable<RecurringJobDto> jobs, string id) =>
		jobs.FirstOrDefault(job => job.Id == id)?.NextExecution is { } at
			? new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc))
			: null;
}