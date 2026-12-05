using Hangfire;
using Hangfire.Server;

namespace Jobs.Infrastructure.Jobs;

public interface IBggRefreshJob
{
	[JobDisplayName("BGG refresh")]
	[Queue(BggQueue.Name)]
	Task RunAsync(PerformContext? context, CancellationToken cancellationToken);
}