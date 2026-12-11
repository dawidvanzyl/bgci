import type { JobsDashboardPage } from '../pages/JobsDashboardPage';

export const syncJobId = 'bgg-sync';

const failedRunTimeoutMs = 90_000;

const pastTime = '(?:just now|\\d+ minutes? ago)';
const clockTime = '\\(\\d{2}:\\d{2} UTC\\)';

/** The time of a run that ended a moment ago, or a few minutes ago after a slow seed. */
export const recentTime = new RegExp(`^\\s*${pastTime}\\s*$`);

/** As `recentTime`, followed by the clock time of the run. */
export const recentRunPattern = new RegExp(`^\\s*${pastTime} ${clockTime}\\s*$`);

export const nextRunPattern = new RegExp(
	`^\\s*in (?:1 minute|1 hour|(?:[2-9]|[1-9]\\d+) (?:minutes|hours)) ${clockTime}\\s*$`
);

/** Waits until the sync job has used all its attempts, which puts it on the Failed list. */
export async function waitForSyncToGiveUp(dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.waitUntilFailed('BGG sync', { timeout: failedRunTimeoutMs });
}

/** Runs the scheduled sync now and waits until it has used all its attempts. */
export async function runScheduledSyncUntilGivenUp(dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.triggerRecurringJob(syncJobId);
	await waitForSyncToGiveUp(dashboard);
}
