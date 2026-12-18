using Hangfire;
using Hangfire.Server;

namespace Jobs.Infrastructure.Jobs;

public interface IBggOwnerImportJob
{
	[JobDisplayName("BGG owner import")]
	[Queue(BggQueue.Name)]
	Task RunAsync(Guid gameId, PerformContext? context, CancellationToken cancellationToken);
}
