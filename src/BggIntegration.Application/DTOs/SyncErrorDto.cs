using BggIntegration.Application.Models;

namespace BggIntegration.Application.DTOs;

public sealed record SyncErrorDto(
	DateTimeOffset EndedAt,
	BggRunJob Job,
	bool Manual,
	BggSyncRunResult Result,
	string? Message,
	IReadOnlyList<FailedGameDto> FailedGames);