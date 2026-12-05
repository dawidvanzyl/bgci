using BggIntegration.Application.Models;

namespace BggIntegration.Application.Abstractions;

public interface IBggSyncRunLog
{
	Task RecordAsync(BggSyncRunRecord record, CancellationToken cancellationToken = default);

	Task<BggSyncRunRecord?> GetLatestAsync(CancellationToken cancellationToken = default);
}