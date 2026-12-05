namespace Jobs.Worker.Tests;

// AddJobsWorker changes the static GlobalJobFilters.Filters of Hangfire, which is not thread-safe.
// Every test class that calls it or reads those filters joins this collection, so they never run in parallel.
public static class GlobalJobFiltersCollection
{
	public const string Name = "GlobalJobFilters";
}