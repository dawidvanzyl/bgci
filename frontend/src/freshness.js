import { relativeTime, timeToNextRun } from './relativeTime.js';

const MS_PER_DAY = 86_400_000;

export const JOB_LABELS = [
	['membershipSync', 'Collection sync'],
	['refresh', 'Game refresh'],
];

// The scheduler leaves the next run in the past for as long as that slot has not run
export function jobMissed(job, now) {
	if (!job?.nextRunAt) return false;
	const slot = new Date(job.nextRunAt);
	return slot < now && (!job.lastRun || new Date(job.lastRun.endedAt) < slot);
}

export const refreshMissed = (refresh, now) => jobMissed(refresh, now);

/** Whether a missed job has missed more than its last run. */
export const severalRunsMissed = (job, now) => now - new Date(job.nextRunAt) >= MS_PER_DAY;

/** Reads once why the BGG values of a game are old, for many games. */
export function staleReasonReader(refresh, now) {
	const unread = new Set((refresh?.lastRun?.failedGames ?? []).map((game) => game.bggId));
	const missed = refreshMissed(refresh, now);
	return (game) => {
		if (unread.has(game.bggId)) return 'unread';
		return missed ? 'missed' : null;
	};
}

/** Why the BGG values of a game are old: `unread`, `missed`, or null. A game added by hand has none. */
export const staleReason = (game, refresh, now) => (game.bggId ? staleReasonReader(refresh, now)(game) : null);

export function freshnessReader(refresh, now) {
	const reasonOf = staleReasonReader(refresh, now);
	return (game) => {
		if (!game.bggId) return 'hand';
		return reasonOf(game) ? 'stale' : 'fresh';
	};
}

export const gameFreshness = (game, refresh, now) => freshnessReader(refresh, now)(game);

function noRunWords(config, nextRunAt) {
	if (!config.bggConfigured) return 'Not configured';
	return nextRunAt ? 'No runs yet' : 'Not scheduled';
}

export function freshnessLine(config, refresh, now) {
	if (!refresh) return '';
	const { lastRun, nextRunAt } = refresh;
	if (!lastRun) return noRunWords(config, nextRunAt);
	const next = nextRunAt ? timeToNextRun(nextRunAt, now) : 'not scheduled';
	return `BGG values from ${relativeTime(lastRun.endedAt, now)} · next refresh ${next}`;
}

export function updatedLine(config, refresh, now) {
	if (!refresh) return '';
	const { lastRun, nextRunAt } = refresh;
	return lastRun ? `Updated ${relativeTime(lastRun.endedAt, now)}` : noRunWords(config, nextRunAt);
}

export function shelfBanner(config, status, now) {
	if (!config.bggConfigured) return { kind: 'notConfigured' };
	if (!config.bggReachable) return { kind: 'unreachable' };
	const missed = JOB_LABELS.find(([key]) => jobMissed(status?.[key], now));
	if (!missed) return null;
	const [key, job] = missed;
	const runs = severalRunsMissed(status[key], now) ? 'runs' : 'run';
	return { kind: 'stale', job, message: `${job} missed ${runs}. Values may be old.` };
}
