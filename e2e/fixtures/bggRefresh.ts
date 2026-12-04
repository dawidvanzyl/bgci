import type { JobsDashboardPage } from '../pages/JobsDashboardPage';

export const refreshJobId = 'bgg-refresh';

/** A test that waits only for refresh runs that succeed: its seed, its job waits and its reloads. */
export const refreshTestTimeoutMs = 90_000;

/** A test that waits for a refresh run that stops: each of its three attempts takes about 14 s. */
export const stoppedRefreshTestTimeoutMs = 180_000;

const failedRunTimeoutMs = 90_000;

/** Runs the refresh job now and waits until the test has `runs` succeeded refresh jobs in total. */
export async function runRefresh(dashboard: JobsDashboardPage, runs = 1): Promise<void> {
	await dashboard.triggerRecurringJob(refreshJobId);
	await dashboard.waitUntilSucceeded('BGG refresh', runs);
}

/** Runs the refresh job now and waits until it has stopped for good, which puts it on the Failed list. */
export async function runStoppedRefresh(dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.triggerRecurringJob(refreshJobId);
	await dashboard.waitUntilFailed('BGG refresh', { timeout: failedRunTimeoutMs });
}
