using Hangfire;
using Hangfire.Server;
using Jobs.Application.Models;

namespace Jobs.Infrastructure.Jobs;

public interface IBggRatingJob
{
	[JobDisplayName("BGG rating")]
	[Queue(BggQueue.Name)]
	Task<BggWriteJobResult> RunAsync(Guid requestId, PerformContext? context, CancellationToken cancellationToken);
}
