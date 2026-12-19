using Hangfire;
using Hangfire.Server;
using Jobs.Application.Models;

namespace Jobs.Infrastructure.Jobs;

public interface IBggAgeVoteJob
{
	[JobDisplayName("BGG age vote")]
	[Queue(BggQueue.Name)]
	Task<BggWriteJobResult> RunAsync(Guid requestId, PerformContext? context, CancellationToken cancellationToken);
}