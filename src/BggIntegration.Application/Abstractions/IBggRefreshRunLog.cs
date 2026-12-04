using BggIntegration.Application.Models;

namespace BggIntegration.Application.Abstractions;

public interface IBggRefreshRunLog
{
	Task RecordAsync(BggRefreshRunRecord record, CancellationToken cancellationToken = default);
}