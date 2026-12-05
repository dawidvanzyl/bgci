using BggIntegration.Application.Models;

namespace BggIntegration.Application.DTOs;

public sealed record MembershipSyncRunDto(DateTimeOffset EndedAt, BggSyncRunResult Result, string? Message, bool Manual);