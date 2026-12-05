namespace Jobs.Infrastructure.Models;

internal sealed record BggSyncRunPayload(string Trigger, int Added, int Removed, IReadOnlyList<int> FailedBggIds, string? Failure = null);