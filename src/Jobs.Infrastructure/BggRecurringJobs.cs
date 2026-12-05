namespace Jobs.Infrastructure;

/// <summary>The ids of the recurring jobs that the jobs service registers and the API reads.</summary>
public static class BggRecurringJobs
{
	public const string SyncJobId = "bgg-sync";
	public const string RefreshJobId = "bgg-refresh";
}