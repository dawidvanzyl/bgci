import { describe, expect, it } from 'vitest';
import {
	errorBadge,
	errorJobLabel,
	failedGameLabel,
	nextRunText,
	refreshCounts,
	shownErrors,
	statusIcon,
	statusSentence,
	statusText,
	statusTitle,
} from '../src/syncStatusText.js';
import {
	createJobsStatus,
	createRefreshRun,
	createSyncError,
	createSyncErrors,
	createSyncRun,
} from './factories/syncStatus.js';

const now = new Date('2026-12-04T12:00:00+00:00');
const readError = 'Could not read your BGG collection. BGG sent a response the app could not read. Try again later.';
const failedSync = createSyncRun({ result: 'failed', message: readError });
const stoppedSync = createSyncRun({ result: 'stopped', message: 'BGG was unavailable.' });
const failedRefresh = createRefreshRun({ result: 'failed', message: 'The refresh failed.' });
const failedGames = createRefreshRun({ failed: 2 });

describe('statusText', () => {
	it.each([
		['succeeded', 'Synced 2 hours ago'],
		['stopped', 'Sync stopped 2 hours ago'],
		['failed', 'Sync failed 2 hours ago'],
	])('names a membership sync that %s', { tags: ['145UC6'] }, (result, text) => {
		expect(statusText(createJobsStatus({ sync: createSyncRun({ result }) }).membershipSync, now)).toBe(text);
	});

	it('says when no sync ran yet', { tags: ['145UC6'] }, () => {
		expect(statusText(createJobsStatus({ sync: null }).membershipSync, now)).toBe('Not synced yet');
	});

	it('reads a run that ends ahead of the browser clock as just now', { tags: ['145UC6'] }, () => {
		const sync = createSyncRun({ endedAt: '2026-12-04T12:00:03+00:00' });

		expect(statusText(createJobsStatus({ sync }).membershipSync, now)).toBe('Synced just now');
	});
});

describe('statusIcon', () => {
	it.each([
		['a failed sync', { sync: failedSync }, 'amber'],
		['a failed refresh', { refresh: failedRefresh }, 'amber'],
		['a refresh with failed games', { refresh: failedGames }, 'amber'],
		['a stopped sync', { sync: stoppedSync }, 'blue'],
		['a stopped sync and failed games', { sync: stoppedSync, refresh: failedGames }, 'amber'],
		['two runs that succeeded', {}, null],
		['no runs', { sync: null, refresh: null }, null],
		['a stopped refresh only', { refresh: createRefreshRun({ result: 'stopped' }) }, null],
	])('gives %s its icon', { tags: ['145UC7'] }, (_, runs, icon) => {
		expect(statusIcon(createJobsStatus(runs))).toBe(icon);
	});

	it.each([
		[{ sync: failedSync }, 'Sync failed 2 hours ago. Could not read your BGG collection.'],
		[{ sync: stoppedSync }, 'Sync stopped 2 hours ago. BGG was unavailable.'],
		[{ refresh: failedGames }, 'Synced 2 hours ago. The last refresh could not refresh 2 games.'],
		[
			{ sync: null, refresh: createRefreshRun({ failed: 1 }) },
			'Not synced yet. The last refresh could not refresh 1 game.',
		],
		[{ refresh: failedRefresh }, 'Synced 2 hours ago. The last refresh failed.'],
		[{}, null],
	])('explains the icon in one sentence', { tags: ['145UC7'] }, (runs, sentence) => {
		expect(statusSentence(createJobsStatus(runs), now)).toBe(sentence);
	});

	it('adds a notice to the title, with or without an icon', { tags: ['145UC7'] }, () => {
		expect(statusTitle(createJobsStatus(), now, 'Notice.')).toBe('Notice.');
		expect(statusTitle(createJobsStatus({ sync: stoppedSync }), now, 'Notice.')).toBe(
			'Sync stopped 2 hours ago. BGG was unavailable. Notice.'
		);
	});
});

describe('panel texts', () => {
	it('counts one changed game in the singular', () => {
		expect(refreshCounts(createRefreshRun({ changed: 1, failed: 1 }))).toBe('1 game changed · 1 failed');
	});

	it.each([
		['2026-12-05T10:00:00+00:00', 'Next run in 22 hours'],
		['2026-12-04T11:00:00+00:00', 'Next run in 1 minute'],
		['2026-12-04T12:00:00+00:00', 'Next run in 1 minute'],
		[null, null],
	])('reads the next run %s', (nextRunAt, text) => {
		expect(nextRunText(nextRunAt, now)).toBe(text);
	});

	it('shows no badge on a refresh that succeeded with failed games', () => {
		expect(errorBadge(createSyncError({ job: 'refresh', result: 'succeeded' }))).toBeNull();
		expect(errorBadge(createSyncError({ job: 'refresh', result: 'failed' }))).toBe('Failed');
	});

	it('shows the BGG id of a failed game that has no name', () => {
		expect(failedGameLabel({ bggId: 230802, name: null })).toBe('230802');
	});
});

describe('shownErrors', () => {
	it('shows the newest 5 of 7 errors with a Show all label', { tags: ['145UC9'] }, () => {
		const errors = createSyncErrors(7);

		expect(shownErrors(errors, 7, false)).toEqual({ rows: errors.slice(0, 5), showAllLabel: 'Show all 7 errors' });
	});

	it('shows every error after Show all', { tags: ['145UC9'] }, () => {
		const errors = createSyncErrors(7);

		expect(shownErrors(errors, 7, true)).toEqual({ rows: errors, showAllLabel: null });
	});

	it('shows all 3 errors with no label', { tags: ['145UC9'] }, () => {
		const errors = createSyncErrors(3);

		expect(shownErrors(errors, 3, false)).toEqual({ rows: errors, showAllLabel: null });
	});
});

describe('errorJobLabel', () => {
	it.each([
		[{ manual: true }, 'Membership sync (Sync BGG)'],
		[{ manual: false }, 'Membership sync'],
		[{ job: 'refresh' }, 'Refresh'],
	])('names the job of an error', { tags: ['145UC10'] }, (error, label) => {
		expect(errorJobLabel(createSyncError(error))).toBe(label);
	});
});
