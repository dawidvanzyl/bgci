import { relativeTime } from './relativeTime.js';

const MS_PER_DAY = 86_400_000;

const JOB_LABELS = [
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

export function freshnessReader(refresh, now) {
	const unread = new Set((refresh?.lastRun?.failedGames ?? []).map((game) => game.bggId));
	const missed = refreshMissed(refresh, now);
	return (game) => {
		if (!game.bggId) return 'hand';
		return missed || unread.has(game.bggId) ? 'stale' : 'fresh';
	};
}

export const gameFreshness = (game, refresh, now) => freshnessReader(refresh, now)(game);

export function freshnessLine(config, refresh, now) {
	if (!refresh) return '';
	const { lastRun, nextRunAt } = refresh;
	if (!lastRun) {
		if (!config.bggConfigured) return 'Not configured';
		return nextRunAt ? 'No runs yet' : 'Not scheduled';
	}
	// A run that is already due starts soon, so it never reads as a time in the past
	const next = nextRunAt ? relativeTime(Math.max(new Date(nextRunAt), now.getTime() + 1), now) : 'not scheduled';
	return `BGG values from ${relativeTime(lastRun.endedAt, now)} · next refresh ${next}`;
}

export function shelfBanner(config, status, now) {
	if (!config.bggConfigured) return { kind: 'notConfigured' };
	if (!config.bggReachable) return { kind: 'unreachable' };
	const missed = JOB_LABELS.find(([key]) => jobMissed(status?.[key], now));
	if (!missed) return null;
	const [key, job] = missed;
	const severalRuns = now - new Date(status[key].nextRunAt) >= MS_PER_DAY;
	return { kind: 'stale', job, message: `${job} missed ${severalRuns ? 'runs' : 'run'}. Values may be old.` };
}
