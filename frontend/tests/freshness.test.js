import { describe, expect, it } from 'vitest';
import {
	freshnessLine,
	gameFreshness,
	jobMissed,
	severalRunsMissed,
	shelfBanner,
	staleReason,
	updatedLine,
} from '../src/freshness.js';
import { createGame } from './factories/gameFactory.js';
import { createJobsStatus, createRefreshRun, createSyncRun } from './factories/syncStatus.js';

const now = new Date('2026-12-04T12:00:00+00:00');
const onTime = { lastRun: createRefreshRun(), nextRunAt: '2026-12-05T04:30:00+00:00' };
const missed = {
	lastRun: createRefreshRun({ endedAt: '2026-12-03T04:31:00+00:00' }),
	nextRunAt: '2026-12-04T04:30:00+00:00',
};
const config = { bggConfigured: true, bggReachable: true };

describe('game freshness', () => {
	it('is old when the last refresh could not read the game', { tags: ['164UC5'] }, () => {
		const refresh = { ...onTime, lastRun: createRefreshRun({ failedGames: [{ bggId: 13, name: 'Catan' }] }) };

		expect(gameFreshness(createGame({ bggId: 13 }), refresh, now)).toBe('stale');
	});

	it('is old when the refresh last ran before its last scheduled slot', { tags: ['164UC5'] }, () => {
		expect(gameFreshness(createGame({ bggId: 13 }), missed, now)).toBe('stale');
		expect(gameFreshness(createGame({ bggId: 13 }), { ...missed, lastRun: null }, now)).toBe('stale');
	});

	it('is fresh for a sent game read by an on-time refresh', { tags: ['164UC5'] }, () => {
		expect(gameFreshness(createGame({ bggId: 13 }), onTime, now)).toBe('fresh');
	});

	it('does not apply to a game added by hand', { tags: ['164UC5'] }, () => {
		expect(gameFreshness(createGame(), missed, now)).toBe('hand');
	});
});

describe('staleReason', () => {
	const unread = { ...missed, lastRun: createRefreshRun({ failedGames: [{ bggId: 13, name: 'Catan' }] }) };

	it.each([
		['unread', unread],
		['missed', missed],
		[null, onTime],
	])('gives %s for a BGG game, and agrees with the freshness', { tags: ['165UC3'] }, (reason, refresh) => {
		const game = createGame({ bggId: 13 });

		expect(staleReason(game, refresh, now)).toBe(reason);
		expect(gameFreshness(game, refresh, now)).toBe(reason ? 'stale' : 'fresh');
	});

	it('gives none for a game added by hand', { tags: ['165UC3'] }, () => {
		expect(staleReason(createGame(), missed, now)).toBeNull();
	});
});

describe('jobMissed', () => {
	it('is false with no schedule and when the slot already ran', { tags: ['164UC11'] }, () => {
		expect(jobMissed({ lastRun: null, nextRunAt: null }, now)).toBe(false);
		expect(jobMissed({ lastRun: createRefreshRun(), nextRunAt: '2026-12-04T06:00:00+00:00' }, now)).toBe(false);
		expect(jobMissed(undefined, now)).toBe(false);
	});
});

describe('severalRunsMissed', () => {
	it('is true from a day after the missed slot', { tags: ['168UC1'] }, () => {
		expect(severalRunsMissed({ nextRunAt: '2026-12-03T12:00:01+00:00' }, now)).toBe(false);
		expect(severalRunsMissed({ nextRunAt: '2026-12-03T12:00:00+00:00' }, now)).toBe(true);
	});
});

describe('freshnessLine', () => {
	it('gives the time of the values and of the next refresh', { tags: ['164UC12'] }, () => {
		expect(freshnessLine(config, onTime, now)).toBe('BGG values from 5 hours ago · next refresh in 16 hours');
	});

	it('never puts a due refresh in the past', { tags: ['164UC12'] }, () => {
		expect(freshnessLine(config, missed, now)).toBe('BGG values from yesterday · next refresh in 1 minute');
	});

	it('says when no refresh is scheduled', { tags: ['164UC12'] }, () => {
		expect(freshnessLine(config, { ...onTime, nextRunAt: null }, now)).toBe(
			'BGG values from 5 hours ago · next refresh not scheduled'
		);
	});

	it.each([
		[true, '2026-12-05T04:30:00+00:00', 'No runs yet'],
		[true, null, 'Not scheduled'],
		[false, null, 'Not configured'],
	])(
		'with no run yet shows the job status (configured %s, next %s)',
		{ tags: ['164UC12'] },
		(bggConfigured, nextRunAt, expected) => {
			expect(freshnessLine({ ...config, bggConfigured }, { lastRun: null, nextRunAt }, now)).toBe(expected);
		}
	);

	it('is empty when the job status did not load', { tags: ['164UC12'] }, () => {
		expect(freshnessLine(config, undefined, now)).toBe('');
	});
});

describe('shelfBanner', () => {
	const stale = createJobsStatus({ sync: createSyncRun({ endedAt: '2026-12-03T04:00:00+00:00' }) });
	stale.membershipSync.nextRunAt = '2026-12-04T04:00:00+00:00';

	it('puts not configured before unreachable before a missed run', { tags: ['164UC13'] }, () => {
		expect(shelfBanner({ bggConfigured: false, bggReachable: false }, stale, now).kind).toBe('notConfigured');
		expect(shelfBanner({ bggConfigured: true, bggReachable: false }, stale, now).kind).toBe('unreachable');
		expect(shelfBanner(config, stale, now)).toEqual({
			kind: 'stale',
			job: 'Collection sync',
			message: 'Collection sync missed run. Values may be old.',
		});
	});

	it('says runs when more than a day of runs is missed', { tags: ['164UC13'] }, () => {
		const banner = shelfBanner(config, stale, new Date('2026-12-06T12:00:00+00:00'));

		expect(banner.message).toBe('Collection sync missed runs. Values may be old.');
	});

	it('shows nothing when every job is on time or unknown', { tags: ['164UC13'] }, () => {
		expect(shelfBanner(config, createJobsStatus(), now)).toBeNull();
		expect(shelfBanner(config, null, now)).toBeNull();
	});
});

describe('phone Charts title line', () => {
	it('says when the last run ended', { tags: ['169UC4'] }, () => {
		const refresh = { ...onTime, lastRun: createRefreshRun({ endedAt: '2026-12-04T09:00:00+00:00' }) };

		expect(updatedLine(config, refresh, now)).toBe('Updated 3 hours ago');
	});

	it.each([
		['Not configured', { bggConfigured: false }, onTime.nextRunAt],
		['No runs yet', config, onTime.nextRunAt],
		['Not scheduled', config, null],
	])('says "%s" before the first run', { tags: ['169UC4'] }, (words, appConfig, nextRunAt) => {
		expect(updatedLine(appConfig, { lastRun: null, nextRunAt }, now)).toBe(words);
	});

	it('says nothing when the job status is unknown', { tags: ['169UC4'] }, () => {
		expect(updatedLine(config, undefined, now)).toBe('');
	});
});
