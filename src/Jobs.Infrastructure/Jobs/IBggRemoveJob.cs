using Hangfire;
using Hangfire.Server;
using Jobs.Application.Models;

namespace Jobs.Infrastructure.Jobs;

public interface IBggRemoveJob
{
	[JobDisplayName("BGG remove")]
	[Queue(BggQueue.Name)]
	Task<BggWriteJobResult> RunAsync(Guid requestId, PerformContext? context, CancellationToken cancellationToken);
}