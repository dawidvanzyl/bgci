namespace Jobs.Application.Abstractions;

public interface IBggOwnerImportQueue
{
	Task QueueImportAsync(Guid gameId, CancellationToken cancellationToken = default);
}
