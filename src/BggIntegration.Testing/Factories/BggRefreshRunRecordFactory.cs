using BggIntegration.Application.Commands;
using BggIntegration.Application.Models;

namespace BggIntegration.Testing.Factories;

/// <summary>
/// Builds a valid <see cref="BggRefreshRunRecord"/>. By default a run that succeeded and refreshed nothing.
/// </summary>
public static class BggRefreshRunRecordFactory
{
	public static BggRefreshRunRecord Create(
		int refreshed = 0,
		int changed = 0,
		IReadOnlyList<int>? failedBggIds = null,
		BggSyncRunResult result = BggSyncRunResult.Succeeded,
		string? error = null,
		BggRunFailure? failure = null)
	{
		var startedAt = new DateTimeOffset(2026, 12, 3, 4, 30, 0, TimeSpan.Zero);
		return new BggRefreshRunRecord(
			RunBggRefreshCommandHandler.JobType,
			RunBggRefreshCommandHandler.Account,
			refreshed,
			changed,
			failedBggIds ?? [],
			result,
			error,
			startedAt,
			startedAt.AddSeconds(5),
			failure);
	}
}