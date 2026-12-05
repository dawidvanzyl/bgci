import { relativeTime } from './relativeTime.js';

const SHOWN_ERRORS = 5;

const STATUS_LEADS = { succeeded: 'Synced', stopped: 'Sync stopped', failed: 'Sync failed' };
const RESULT_LABELS = { succeeded: 'Succeeded', stopped: 'Stopped', failed: 'Failed' };
const RESULT_TONES = { succeeded: 'green', stopped: 'blue', failed: 'amber' };

const games = (count) => `${count} game${count === 1 ? '' : 's'}`;

// A run that ended cannot lie ahead, even when the browser clock is behind the server clock
export function endedText(endedAt, now) {
	return relativeTime(Math.min(new Date(endedAt), now), now);
}

// A run that is already due starts soon, so it never reads as a time in the past
export function nextRunText(nextRunAt, now) {
	if (!nextRunAt) return null;
	return `Next run ${relativeTime(Math.max(new Date(nextRunAt), now.getTime() + 1), now)}`;
}

export function statusText(membershipSync, now) {
	const run = membershipSync.lastRun;
	return run ? `${STATUS_LEADS[run.result]} ${endedText(run.endedAt, now)}` : 'Not synced yet';
}

export function statusIcon(status) {
	const sync = status.membershipSync.lastRun;
	const refresh = status.refresh.lastRun;
	if (sync?.result === 'failed' || refresh?.result === 'failed' || refresh?.failed > 0) return 'amber';
	return sync?.result === 'stopped' ? 'blue' : null;
}

export function firstSentence(message) {
	const end = message.indexOf('. ');
	return end < 0 ? message : message.slice(0, end + 1);
}

export function runMessage(run) {
	return run.result !== 'succeeded' && run.message ? firstSentence(run.message) : null;
}

function refreshSentence(refresh) {
	if (refresh?.result === 'failed') return 'The last refresh failed.';
	return refresh?.failed > 0 ? `The last refresh could not refresh ${games(refresh.failed)}.` : null;
}

export function statusSentence(status, now) {
	if (!statusIcon(status)) return null;
	const sync = status.membershipSync.lastRun;
	return [
		`${statusText(status.membershipSync, now)}.`,
		sync && runMessage(sync),
		refreshSentence(status.refresh.lastRun),
	]
		.filter(Boolean)
		.join(' ');
}

export function statusTitle(status, now, notice) {
	return [statusSentence(status, now), notice].filter(Boolean).join(' ') || null;
}

export const resultLabel = (result) => RESULT_LABELS[result];

export const resultTone = (result) => RESULT_TONES[result];

export function refreshCounts(lastRun) {
	return `${games(lastRun.changed)} changed · ${lastRun.failed} failed`;
}

export function errorJobLabel(error) {
	if (error.job === 'refresh') return 'Refresh';
	return error.manual ? 'Membership sync (Sync BGG)' : 'Membership sync';
}

export function errorBadge(error) {
	return error.job === 'refresh' && error.result === 'succeeded' ? null : resultLabel(error.result);
}

export const errorKey = (error) => `${error.endedAt} ${error.job}`;

export const failedGameLabel = (game) => game.name ?? String(game.bggId);

export function shownErrors(errors, errorCount, showAll) {
	if (showAll || errors.length <= SHOWN_ERRORS) return { rows: errors, showAllLabel: null };
	return { rows: errors.slice(0, SHOWN_ERRORS), showAllLabel: `Show all ${errorCount} errors` };
}
