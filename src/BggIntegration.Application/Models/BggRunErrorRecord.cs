namespace BggIntegration.Application.Models;

public sealed record BggRunErrorRecord(
	BggRunJob Job,
	BggSyncTrigger? Trigger,
	BggSyncRunResult Result,
	BggRunFailure? Failure,
	IReadOnlyList<int> FailedBggIds,
	DateTimeOffset EndedAt);