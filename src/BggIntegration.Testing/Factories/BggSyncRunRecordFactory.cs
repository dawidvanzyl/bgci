using BggIntegration.Application.Commands;
using BggIntegration.Application.Models;

namespace BggIntegration.Testing.Factories;

/// <summary>
/// Builds a valid <see cref="BggSyncRunRecord"/>. By default a manual run that succeeded and changed nothing.
/// </summary>
public static class BggSyncRunRecordFactory
{
	public static BggSyncRunRecord Create(
		BggSyncTrigger trigger = BggSyncTrigger.Manual,
		BggSyncRunResult result = BggSyncRunResult.Succeeded,
		string? error = null,
		BggRunFailure? failure = null)
	{
		var startedAt = new DateTimeOffset(2026, 12, 1, 4, 0, 0, TimeSpan.Zero);
		return new BggSyncRunRecord(
			RunBggSyncCommandHandler.JobType,
			RunBggSyncCommandHandler.Account,
			trigger,
			0,
			0,
			[],
			result,
			error,
			startedAt,
			startedAt.AddSeconds(5),
			failure);
	}
}