import { coverFlag, FLAG_WORDS, isProblem, PROBLEM_FLAGS } from './coverFlag.js';
import { freshnessReader, JOB_LABELS, jobMissed, severalRunsMissed, staleReasonReader } from './freshness.js';
import { pendingWaitText, STALE_TEXTS } from './gameModel.js';
import { relativeTime, timeToNextRun } from './relativeTime.js';
import { byName, plural } from './shelfModel.js';

export const SYNC_REQUEST_FAILED = 'Could not start the sync. Check that the app is running, then try again.';
export const STATUS_UNREADABLE = 'Could not load the sync status. Check that the app is running, then try again.';

const SYNC_JOB = 'membershipSync';

const JOB_IDS = { [SYNC_JOB]: 'sync', refresh: 'refresh' };

const JOB_DOES = {
	[SYNC_JOB]: 'Reads your BGG collection. Adds games that are new on BGG, removes games gone from BGG.',
	refresh:
		'Re-reads rating, weight, rating count and rank of every stored BGG game, in batches of 20. Stores a snapshot when a value changed.',
};

const ATTENTION_LEVELS = ['fail', 'stale', 'off'];

const runFailed = (run) => run.result === 'failed' || run.result === 'stopped';

/** The level and the state word of a job. The first rule that applies wins. */
export function jobHealth(key, job, { bggConfigured, syncRunning }, now) {
	const health = (level, state) => ({ level, state });
	if (!bggConfigured) return health('off', 'Not configured');
	if (!job.nextRunAt) return health('off', 'Not scheduled');
	if (key === SYNC_JOB && syncRunning) return health('busy', 'Running now');
	if (!job.lastRun) return health('none', 'No runs yet');
	if (runFailed(job.lastRun)) return health('fail', 'Last run failed');
	if (jobMissed(job, now)) return health('stale', severalRunsMissed(job, now) ? 'Missed runs' : 'Missed run');
	if (job.lastRun.failed > 0) return health('warn', `${plural(job.lastRun.failed, 'game')} not read`);
	return health('ok', 'Up to date');
}

// A run that ended cannot lie ahead, even when the browser clock is behind the server clock
const endedText = (endedAt, now) => relativeTime(Math.min(new Date(endedAt), now), now);

export const clockText = (time) => `${new Date(time).toISOString().slice(11, 16)} UTC`;

export const lastRunText = (run, now) => (run ? `${endedText(run.endedAt, now)} (${clockText(run.endedAt)})` : 'never');

export const nextRunText = (nextRunAt, now) =>
	nextRunAt ? `${timeToNextRun(nextRunAt, now)} (${clockText(nextRunAt)})` : 'not scheduled';

export const scheduleText = (nextRunAt) => (nextRunAt ? `daily at ${clockText(nextRunAt)}` : 'not scheduled');

export function timesText({ lastRun, nextRunAt }, now) {
	const last = lastRun ? endedText(lastRun.endedAt, now) : 'never';
	const next = nextRunAt ? timeToNextRun(nextRunAt, now) : 'not scheduled';
	return `Last ${last} · next ${next}`;
}

function firstSentence(message) {
	const end = message.indexOf('. ');
	return end < 0 ? message : message.slice(0, end + 1);
}

export function resultText(key, run) {
	if (!run) return null;
	const trigger = run.manual ? 'Manual run' : 'Scheduled run';
	const summary = key === SYNC_JOB ? trigger : `${run.changed} changed, ${run.failed} not read`;
	return runFailed(run) && run.message ? `${summary} · ${firstSentence(run.message)}` : summary;
}

/** Everything the two job panels show, in the order Collection sync, Game refresh. */
export function jobCards(status, context, now) {
	return JOB_LABELS.map(([key, label]) => {
		const job = status[key];
		return {
			id: JOB_IDS[key],
			label,
			...jobHealth(key, job, context, now),
			schedule: scheduleText(job.nextRunAt),
			lastRun: lastRunText(job.lastRun, now),
			nextRun: nextRunText(job.nextRunAt, now),
			lastClock: job.lastRun ? clockText(job.lastRun.endedAt) : 'never',
			nextClock: job.nextRunAt ? clockText(job.nextRunAt) : 'not scheduled',
			times: timesText(job, now),
			result: resultText(key, job.lastRun),
			does: JOB_DOES[key],
		};
	});
}

function gameItems(games, refresh, bggReachable, now) {
	const freshnessOf = freshnessReader(refresh, now);
	const reasonOf = staleReasonReader(refresh, now);
	const texts = {
		failed: (game) => [`${game.name} was not added on BGG`, 'The game stays on your shelf and the sync keeps it.'],
		pending: (game) => [`${game.name} is waiting to be sent to BGG`, pendingWaitText(bggReachable)],
		stale: (game) => [`${game.name} has old BGG values`, STALE_TEXTS[reasonOf(game)]],
	};
	return games
		.map((game) => ({ game, kind: coverFlag(game, freshnessOf(game)) }))
		.filter(({ kind }) => isProblem(kind))
		.sort((a, b) => PROBLEM_FLAGS.indexOf(a.kind) - PROBLEM_FLAGS.indexOf(b.kind) || byName(a.game, b.game))
		.map(({ game, kind }) => {
			const [sentence, detail] = texts[kind](game);
			return { kind, gameId: game.id, sentence, detail };
		});
}

function jobItems(status, context, now) {
	if (!context.bggConfigured) return [];
	return JOB_LABELS.flatMap(([key, label]) => {
		const job = status[key];
		const { level, state } = jobHealth(key, job, context, now);
		if (!ATTENTION_LEVELS.includes(level)) return [];
		const lastRun = job.lastRun ? endedText(job.lastRun.endedAt, now) : 'never';
		return {
			kind: level === 'fail' ? 'failed' : 'stale',
			jobId: JOB_IDS[key],
			sentence: `${label}: ${state.toLowerCase()}`,
			detail: level === 'off' ? 'Set BGG_USERNAME, then restart the jobs service.' : `Last run ${lastRun}`,
		};
	});
}

/** The open problems, or null while the job status is unknown and so no count can be given. */
export function needsAttention({ games, status, bggConfigured, bggReachable, syncRunning, now }) {
	if (!status) return null;
	const items = [
		...gameItems(games, status.refresh, bggReachable, now),
		...jobItems(status, { bggConfigured, syncRunning }, now),
	];
	const tone = items.some((item) => item.kind === 'failed') ? 'fail' : 'warn';
	return { items, count: items.length, tone };
}

export function badgeOf(summary) {
	if (!summary?.count) return null;
	const { count, tone } = summary;
	const title = count === 1 ? '1 item needs attention' : `${count} items need attention`;
	return { count, tone, title };
}

/** The word of an item. The desktop list says `Stale` where the rest of the app says `Old values`. */
export const kindWord = (kind, phone) => (kind === 'stale' && !phone ? 'Stale' : FLAG_WORDS[kind]);
