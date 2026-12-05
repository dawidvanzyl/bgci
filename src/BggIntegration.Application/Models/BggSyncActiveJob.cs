namespace BggIntegration.Application.Models;

public sealed record BggSyncActiveJob(BggSyncRunState State, BggSyncTrigger Trigger, DateTimeOffset? StartedAt);