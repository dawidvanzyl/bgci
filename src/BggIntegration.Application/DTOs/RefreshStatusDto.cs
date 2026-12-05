namespace BggIntegration.Application.DTOs;

public sealed record RefreshStatusDto(RefreshRunDto? LastRun, DateTimeOffset? NextRunAt);