namespace BggIntegration.Application.DTOs;

public sealed record MembershipSyncStatusDto(MembershipSyncRunDto? LastRun, DateTimeOffset? NextRunAt);