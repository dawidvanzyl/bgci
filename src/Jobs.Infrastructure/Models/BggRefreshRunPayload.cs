namespace Jobs.Infrastructure.Models;

internal sealed record BggRefreshRunPayload(int Refreshed, int Changed, int Failed, IReadOnlyList<int> FailedBggIds, string? Failure = null);