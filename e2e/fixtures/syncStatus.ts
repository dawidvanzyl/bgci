import type { JobsDashboardPage } from '../pages/JobsDashboardPage';

export const syncJobId = 'bgg-sync';

const failedRunTimeoutMs = 90_000;

/** The warning sign after the status text, in its text form. */
export const warningSign = '⚠︎';

const pastTime = '(?:just now|\\d+ minutes? ago)';

/** The time of a run that ended a moment ago, or a few minutes ago after a slow seed. */
export const recentTime = new RegExp(`^\\s*${pastTime}\\s*$`);

/** The status button text of a recent run with no warning sign. The lead is the text before the time. */
export const statusWithoutIcon = (lead: string): RegExp => new RegExp(`^\\s*${lead} ${pastTime}\\s*$`);

/** As `statusWithoutIcon`, followed by the warning sign. */
export const statusWithIcon = (lead: string): RegExp => new RegExp(`^\\s*${lead} ${pastTime}\\s*${warningSign}\\s*$`);

/** The given status text, followed by the warning sign. */
export const textThenIcon = (text: string): RegExp => new RegExp(`^\\s*${text}\\s*${warningSign}\\s*$`);

export const nextRunPattern = /^\s*Next run in (?:1 minute|1 hour|(?:[2-9]|[1-9]\d+) (?:minutes|hours))\s*$/;

/** Waits until the sync job has used all its attempts, which puts it on the Failed list. */
export async function waitForSyncToGiveUp(dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.waitUntilFailed('BGG sync', { timeout: failedRunTimeoutMs });
}

/** Runs the scheduled sync now and waits until it has used all its attempts. */
export async function runScheduledSyncUntilGivenUp(dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.triggerRecurringJob(syncJobId);
	await waitForSyncToGiveUp(dashboard);
}
