namespace BggIntegration.Application.Abstractions;

public interface IBggSyncQueue
{
	Task QueueManualSyncAsync(CancellationToken cancellationToken = default);
}