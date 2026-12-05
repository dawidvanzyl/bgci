using BggIntegration.Application.Models;

namespace BggIntegration.Application.DTOs;

public sealed record RefreshRunDto(
	DateTimeOffset EndedAt,
	BggSyncRunResult Result,
	string? Message,
	int Changed,
	int Failed,
	IReadOnlyList<FailedGameDto> FailedGames);