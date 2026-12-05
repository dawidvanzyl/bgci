namespace BggIntegration.Application.Models;

public sealed record BggRefreshRunRecord(
	string JobType,
	string Account,
	int Refreshed,
	int Changed,
	IReadOnlyList<int> FailedBggIds,
	BggSyncRunResult Result,
	string? Error,
	DateTimeOffset StartedAt,
	DateTimeOffset EndedAt,
	BggRunFailure? Failure = null);