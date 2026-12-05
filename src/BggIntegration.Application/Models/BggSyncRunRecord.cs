namespace BggIntegration.Application.Models;

public sealed record BggSyncRunRecord(
	string JobType,
	string Account,
	BggSyncTrigger Trigger,
	int Added,
	int Removed,
	IReadOnlyList<int> FailedBggIds,
	BggSyncRunResult Result,
	string? Error,
	DateTimeOffset StartedAt,
	DateTimeOffset EndedAt,
	BggRunFailure? Failure = null);