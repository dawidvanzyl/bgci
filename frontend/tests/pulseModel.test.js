import { describe, expect, it } from 'vitest';
import {
	badgeOf,
	clockText,
	jobCards,
	jobHealth,
	lastRunText,
	needsAttention,
	nextRunText,
	resultText,
	scheduleText,
	timesText,
} from '../src/pulseModel.js';
import { createGame } from './factories/gameFactory.js';
import { createJobsStatus, createRefreshRun, createSyncRun } from './factories/syncStatus.js';

const now = new Date('2026-12-04T12:00:00+00:00');
const configured = { bggConfigured: true, syncRunning: false };
const slotAhead = '2026-12-05T04:00:00+00:00';
const job = (lastRun = createSyncRun(), nextRunAt = slotAhead) => ({ lastRun, nextRunAt });

describe('jobHealth', () => {
	const failedRun = createSyncRun({ result: 'failed' });

	it('is Not configured before every other state', { tags: ['168UC1'] }, () => {
		const context = { bggConfigured: false, syncRunning: true };

		expect(jobHealth('membershipSync', job(failedRun, null), context, now)).toEqual({
			level: 'off',
			state: 'Not configured',
		});
	});

	it('is Not scheduled with no next run, even during a sync', { tags: ['168UC1'] }, () => {
		const context = { ...configured, syncRunning: true };

		expect(jobHealth('membershipSync', job(failedRun, null), context, now)).toEqual({
			level: 'off',
			state: 'Not scheduled',
		});
	});

	it('is Running now for the Collection sync only, during a sync', { tags: ['168UC1'] }, () => {
		const context = { ...configured, syncRunning: true };

		expect(jobHealth('membershipSync', job(failedRun), context, now)).toEqual({
			level: 'busy',
			state: 'Running now',
		});
		expect(jobHealth('refresh', job(createRefreshRun()), context, now).state).toBe('Up to date');
	});

	it('says No runs yet with no run', { tags: ['168UC1'] }, () => {
		expect(jobHealth('refresh', job(null), configured, now)).toEqual({ level: 'none', state: 'No runs yet' });
	});

	it.each(['failed', 'stopped'])('says Last run failed for a %s run', { tags: ['168UC1'] }, (result) => {
		const missed = job(createSyncRun({ result, endedAt: '2026-12-01T04:00:00+00:00' }), '2026-12-02T04:00:00+00:00');

		expect(jobHealth('membershipSync', missed, configured, now)).toEqual({
			level: 'fail',
			state: 'Last run failed',
		});
	});

	it.each([
		['2026-12-04T04:00:00+00:00', 'Missed run'],
		['2026-12-02T04:00:00+00:00', 'Missed runs'],
	])('says the run of slot %s was missed as %s', { tags: ['168UC1'] }, (slot, state) => {
		const missed = job(createRefreshRun({ endedAt: '2026-12-01T04:31:00+00:00', failed: 2 }), slot);

		expect(jobHealth('refresh', missed, configured, now)).toEqual({ level: 'stale', state });
	});

	it.each([
		[1, '1 game not read'],
		[3, '3 games not read'],
	])('counts %i games that a refresh did not read', { tags: ['168UC1'] }, (failed, state) => {
		expect(jobHealth('refresh', job(createRefreshRun({ failed })), configured, now)).toEqual({
			level: 'warn',
			state,
		});
	});

	it('is Up to date for a succeeded run on time', { tags: ['168UC1'] }, () => {
		expect(jobHealth('membershipSync', job(), configured, now)).toEqual({ level: 'ok', state: 'Up to date' });
	});
});

const attentionOf = (overrides = {}) =>
	needsAttention({
		games: [],
		status: createJobsStatus(),
		bggConfigured: true,
		bggReachable: true,
		syncRunning: false,
		now,
		...overrides,
	});

describe('needsAttention', () => {
	const unread = createRefreshRun({
		failed: 2,
		failedGames: [
			{ bggId: 3, name: 'Ark Nova' },
			{ bggId: 4, name: 'Brass' },
		],
	});

	it('lists failed, pending and old-value games by name, then the jobs', { tags: ['168UC2'] }, () => {
		const games = [
			createGame({ name: 'Ark Nova', bggId: 3 }),
			createGame({ name: 'Wingspan', bggId: 5, bggStatus: 'pending' }),
			createGame({ name: 'Root', bggId: 6, bggStatus: 'failed' }),
			createGame({ name: 'Azul', bggId: 7, bggStatus: 'failed' }),
			createGame({ name: 'Catan', bggId: 8 }),
			createGame({ name: 'Chess' }),
		];
		const status = createJobsStatus({ sync: createSyncRun({ result: 'failed' }), refresh: unread });

		const { items } = attentionOf({ games, status });

		expect(items.map((item) => item.sentence)).toEqual([
			'Azul was not added on BGG',
			'Root was not added on BGG',
			'Wingspan is waiting to be sent to BGG',
			'Ark Nova has old BGG values',
			'Collection sync: last run failed',
		]);
		expect(items.map((item) => item.kind)).toEqual(['failed', 'failed', 'pending', 'stale', 'failed']);
	});

	it('lists a failed game with old values once, as failed', { tags: ['168UC2'] }, () => {
		const game = createGame({ name: 'Brass', bggId: 4, bggStatus: 'failed' });

		const { items } = attentionOf({ games: [game], status: createJobsStatus({ refresh: unread }) });

		expect(items).toEqual([
			{
				kind: 'failed',
				gameId: game.id,
				sentence: 'Brass was not added on BGG',
				detail: 'The game stays on your shelf and the sync keeps it.',
			},
		]);
	});

	it.each([
		[true, 'This takes a few seconds.'],
		[false, 'BGG is unreachable, so it waits and retries.'],
	])('says what a pending game waits for with BGG reachable %s', { tags: ['168UC2'] }, (bggReachable, detail) => {
		const games = [createGame({ bggId: 5, bggStatus: 'pending' })];

		expect(attentionOf({ games, bggReachable }).items[0].detail).toBe(detail);
	});

	it('says why the values of a game are old', { tags: ['168UC2'] }, () => {
		const games = [createGame({ bggId: 3 })];
		const missed = createJobsStatus();
		missed.refresh.nextRunAt = '2026-12-04T08:00:00+00:00';

		expect(attentionOf({ games, status: createJobsStatus({ refresh: unread }) }).items[0].detail).toBe(
			'Last refresh could not read it.'
		);
		expect(attentionOf({ games, status: missed }).items[0].detail).toBe('A refresh was missed.');
	});

	it('lists a missed and an unscheduled job with the warning tone', { tags: ['168UC2'] }, () => {
		const status = createJobsStatus();
		status.membershipSync.nextRunAt = null;
		status.refresh.nextRunAt = '2026-12-04T08:00:00+00:00';
		status.refresh.lastRun = createRefreshRun({ endedAt: '2026-12-03T04:31:00+00:00' });

		const summary = attentionOf({ status });

		expect(summary.items).toEqual([
			{
				kind: 'stale',
				jobId: 'sync',
				sentence: 'Collection sync: not scheduled',
				detail: 'Set BGG_USERNAME, then restart the jobs service.',
			},
			{ kind: 'stale', jobId: 'refresh', sentence: 'Game refresh: missed run', detail: 'Last run yesterday' },
		]);
		expect(summary).toMatchObject({ count: 2, tone: 'warn' });
	});

	it('lists no job while BGG is not configured', { tags: ['168UC2'] }, () => {
		const status = createJobsStatus({ sync: createSyncRun({ result: 'failed' }) });

		expect(attentionOf({ status, bggConfigured: false }).items).toEqual([]);
	});

	it('gives no summary while the job status is unknown', { tags: ['168UC2'] }, () => {
		const games = [createGame({ bggId: 5, bggStatus: 'failed' })];

		expect(attentionOf({ games, status: null })).toBeNull();
		expect(badgeOf(null)).toBeNull();
	});
});

describe('badgeOf', () => {
	it('gives no badge for an empty list', { tags: ['168UC2'] }, () => {
		expect(badgeOf(attentionOf())).toBeNull();
	});

	it('counts one item in the singular with the warning tone', { tags: ['168UC2'] }, () => {
		const games = [createGame({ bggId: 5, bggStatus: 'pending' })];

		expect(badgeOf(attentionOf({ games }))).toEqual({
			count: 1,
			tone: 'warn',
			title: '1 item needs attention',
		});
	});

	it('takes the failed tone when any item failed', { tags: ['168UC2'] }, () => {
		const games = [createGame({ bggId: 5, bggStatus: 'pending' }), createGame({ bggId: 6, bggStatus: 'failed' })];

		expect(badgeOf(attentionOf({ games }))).toEqual({
			count: 2,
			tone: 'fail',
			title: '2 items need attention',
		});
	});
});

describe('job panel lines', () => {
	const ended = '2026-12-04T10:00:00+00:00';

	it('gives the relative and the clock time of the last run, or never', { tags: ['168UC3'] }, () => {
		expect(lastRunText(createSyncRun({ endedAt: ended }), now)).toBe('2 hours ago (10:00 UTC)');
		expect(lastRunText(null, now)).toBe('never');
	});

	it('reads a run that ends ahead of the browser clock as just now', { tags: ['168UC3'] }, () => {
		expect(lastRunText(createSyncRun({ endedAt: '2026-12-04T12:03:00+00:00' }), now)).toBe('just now (12:03 UTC)');
	});

	it('gives the next run and the schedule in UTC', { tags: ['168UC3'] }, () => {
		expect(nextRunText('2026-12-05T06:00:00+02:00', now)).toBe('in 16 hours (04:00 UTC)');
		expect(scheduleText('2026-12-05T06:00:00+02:00')).toBe('daily at 04:00 UTC');
		expect(clockText(ended)).toBe('10:00 UTC');
	});

	it('says when a job is not scheduled', { tags: ['168UC3'] }, () => {
		expect(nextRunText(null, now)).toBe('not scheduled');
		expect(scheduleText(null)).toBe('not scheduled');
	});

	it.each([
		[{ manual: false }, 'Scheduled run'],
		[{ manual: true }, 'Manual run'],
		[
			{ manual: true, result: 'failed', message: 'Could not read your BGG collection. Try again.' },
			'Manual run · Could not read your BGG collection.',
		],
		[{ result: 'stopped', message: 'BGG was unavailable.' }, 'Scheduled run · BGG was unavailable.'],
	])('names the trigger and the failure of a sync run %o', { tags: ['168UC3'] }, (run, expected) => {
		expect(resultText('membershipSync', createSyncRun(run))).toBe(expected);
	});

	it('counts the changed and unread games of a refresh, with its failure', { tags: ['168UC3'] }, () => {
		const stopped = createRefreshRun({ result: 'stopped', message: 'BGG was unavailable.', failed: 2 });

		expect(resultText('refresh', createRefreshRun({ changed: 3, failed: 1 }))).toBe('3 changed, 1 not read');
		expect(resultText('refresh', stopped)).toBe('0 changed, 2 not read · BGG was unavailable.');
		expect(resultText('refresh', null)).toBeNull();
	});

	it('puts the last and next run on one line for a phone', { tags: ['168UC3'] }, () => {
		expect(timesText(job(createSyncRun({ endedAt: ended })), now)).toBe('Last 2 hours ago · next in 16 hours');
		expect(timesText(job(null, null), now)).toBe('Last never · next not scheduled');
	});

	it('gives each panel its own lines and what its job does', { tags: ['168UC3'] }, () => {
		const [sync, refresh] = jobCards(createJobsStatus(), configured, now);

		expect(sync).toMatchObject({ id: 'sync', label: 'Collection sync', schedule: 'daily at 04:00 UTC' });
		expect(sync).toMatchObject({ lastClock: '10:00 UTC', nextClock: '04:00 UTC', result: 'Scheduled run' });
		expect(sync.does).toBe('Reads your BGG collection. Adds games that are new on BGG, removes games gone from BGG.');
		expect(refresh).toMatchObject({ id: 'refresh', label: 'Game refresh', result: '0 changed, 0 not read' });
		expect(refresh.does).toContain('Stores a snapshot when a value changed.');
	});
});
