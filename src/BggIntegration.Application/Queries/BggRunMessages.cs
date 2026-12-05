using BggIntegration.Application.Models;

namespace BggIntegration.Application.Queries;

/// <summary>
/// The texts a client gets for a run. The stored error of a run is a raw exception text, which must not reach a client.
/// </summary>
public static class BggRunMessages
{
	public static string? For(BggRunJob job, BggSyncRunResult result, BggRunFailure? failure, int failedGames) =>
		result switch
		{
			BggSyncRunResult.Stopped => ForStopped(failure),
			BggSyncRunResult.Failed => ForFailed(job, failure),
			BggSyncRunResult.Succeeded => job == BggRunJob.Refresh ? ForFailedGames(failedGames) : null,
			_ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
		};

	private static string ForStopped(BggRunFailure? failure) =>
		failure == BggRunFailure.JobsServiceStopped
			? "The jobs service stopped during the run."
			: "BGG was unavailable.";

	private static string ForFailed(BggRunJob job, BggRunFailure? failure) =>
		failure switch
		{
			BggRunFailure.CollectionRead => "Could not read your BGG collection. BGG sent a response the app could not read. Try again later.",
			BggRunFailure.Save => "The refresh ended early because the app could not save the game details. Check that the app is running, then try again.",
			_ => job == BggRunJob.Refresh ? "The refresh failed." : "The sync failed."
		};

	private static string? ForFailedGames(int failedGames) =>
		failedGames switch
		{
			0 => null,
			1 => "1 game could not be refreshed. BGG sent no details for it.",
			_ => $"{failedGames} games could not be refreshed. BGG sent no details for them."
		};
}