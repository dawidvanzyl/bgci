using BggIntegration.Application.Models;
using Hangfire;
using Hangfire.Server;

namespace Jobs.Infrastructure.Jobs;

public interface IBggSyncJob
{
	[JobDisplayName("BGG sync")]
	[Queue(BggQueue.Name)]
	Task RunAsync(BggSyncTrigger trigger, PerformContext? context, CancellationToken cancellationToken);
}