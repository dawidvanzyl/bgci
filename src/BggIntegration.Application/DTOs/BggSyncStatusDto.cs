using BggIntegration.Application.Models;

namespace BggIntegration.Application.DTOs;

public sealed record BggSyncStatusDto(
	BggSyncRunState State,
	BggSyncTrigger Trigger,
	BggSyncRunResult? Result,
	DateTimeOffset? StartedAt,
	DateTimeOffset? EndedAt,
	string? Error);