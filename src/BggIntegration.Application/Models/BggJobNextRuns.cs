namespace BggIntegration.Application.Models;

public sealed record BggJobNextRuns(DateTimeOffset? MembershipSync, DateTimeOffset? Refresh);