using BggIntegration.Application.Models;

namespace BggIntegration.Application.Abstractions;

public interface IBggJobSchedule
{
	Task<BggJobNextRuns> GetNextRunsAsync(CancellationToken cancellationToken = default);
}