using BggIntegration.Application.Models;

namespace BggIntegration.Application.Abstractions;

public interface IBggSyncJobStates
{
	Task<BggSyncActiveJob?> GetActiveAsync(CancellationToken cancellationToken = default);
}