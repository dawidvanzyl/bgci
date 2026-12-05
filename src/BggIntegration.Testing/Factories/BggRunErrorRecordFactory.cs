using BggIntegration.Application.Models;

namespace BggIntegration.Testing.Factories;

/// <summary>
/// Builds a valid <see cref="BggRunErrorRecord"/>. By default a scheduled membership sync that failed.
/// </summary>
public static class BggRunErrorRecordFactory
{
	public static BggRunErrorRecord Create(
		BggRunJob job = BggRunJob.MembershipSync,
		BggSyncTrigger? trigger = null,
		BggSyncRunResult result = BggSyncRunResult.Failed,
		BggRunFailure? failure = null,
		IReadOnlyList<int>? failedBggIds = null,
		DateTimeOffset? endedAt = null)
	{
		return new BggRunErrorRecord(
			job,
			job == BggRunJob.MembershipSync ? trigger ?? BggSyncTrigger.Scheduled : null,
			result,
			failure,
			failedBggIds ?? [],
			endedAt ?? new DateTimeOffset(2026, 12, 3, 4, 0, 0, TimeSpan.Zero));
	}
}