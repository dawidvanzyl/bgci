import { describe, expect, it } from 'vitest';
import { gamesForChanges, latestChanges, weightSpread } from '../src/chartsModel.js';
import { createGame } from './factories/gameFactory.js';
import { createSnapshot } from './factories/snapshotFactory.js';

const older = (overrides) => createSnapshot({ takenAt: '2026-12-01T12:00:00Z', ...overrides });
const newer = (overrides) => createSnapshot({ takenAt: '2026-12-03T12:00:00Z', ...overrides });
const changeOf = (newest, before) =>
	latestChanges([{ game: createGame({ bggId: 13 }), snapshots: [newer(newest), older(before)] }])[0];

describe('latest changes', () => {
	it('gives the game, the date of its newest snapshot and both marks', { tags: ['169UC1'] }, () => {
		const game = createGame({ bggId: 13, name: 'Catan' });
		const snapshots = [
			newer({ bggRating: 7.3, bggRank: 499 }),
			older({ bggRating: 7.1, bggRank: 512 }),
			createSnapshot({ bggRating: 5.0, bggRank: 900 }),
		];

		expect(latestChanges([{ game, snapshots }])).toEqual([
			{
				gameId: game.id,
				name: 'Catan',
				date: '2026-12-03',
				ratingMark: { text: '★ ▲0.2', tone: 'better' },
				rankMark: { text: 'rank ▲13', tone: 'better' },
			},
		]);
	});

	it('marks a lower rating and a higher rank number as worse', { tags: ['169UC1'] }, () => {
		const row = changeOf({ bggRating: 7.0, bggRank: 520 }, { bggRating: 7.2, bggRank: 512 });

		expect(row.ratingMark).toEqual({ text: '★ ▼0.2', tone: 'worse' });
		expect(row.rankMark).toEqual({ text: 'rank ▼8', tone: 'worse' });
	});

	it.each([
		[7.24, 7.26],
		[7.3, 7.36],
	])('takes the change between the shown ratings, from %s to %s', { tags: ['169UC1'] }, (before, after) => {
		expect(changeOf({ bggRating: after }, { bggRating: before }).ratingMark.text).toBe('★ ▲0.1');
	});

	it('marks no change as better', { tags: ['169UC1'] }, () => {
		const row = changeOf({ bggRating: 7.1, bggRank: 512 }, { bggRating: 7.1, bggRank: 512 });

		expect(row.ratingMark).toEqual({ text: '★ ▲0.0', tone: 'better' });
		expect(row.rankMark).toEqual({ text: 'rank ▲0', tone: 'better' });
	});

	it.each([
		[null, 512],
		[512, null],
	])('gives no rank mark with the ranks %s and %s', { tags: ['169UC1'] }, (before, after) => {
		expect(changeOf({ bggRank: after }, { bggRank: before }).rankMark).toBeNull();
	});

	it.each([
		[null, 7.1],
		[7.1, null],
	])('gives no rating mark with the ratings %s and %s', { tags: ['169UC1'] }, (before, after) => {
		expect(changeOf({ bggRating: after }, { bggRating: before }).ratingMark).toBeNull();
	});

	it('gives no row for a game with one snapshot', { tags: ['169UC1'] }, () => {
		expect(latestChanges([{ game: createGame({ bggId: 13 }), snapshots: [newer()] }])).toEqual([]);
	});

	it('lists the newest change first', { tags: ['169UC1'] }, () => {
		const entry = (name, takenAt) => ({
			game: createGame({ bggId: 13, name }),
			snapshots: [createSnapshot({ takenAt }), createSnapshot()],
		});

		const rows = latestChanges([
			entry('Azul', '2026-12-01T12:00:00Z'),
			entry('Catan', '2026-12-03T12:00:00Z'),
			entry('Root', '2026-12-02T12:00:00Z'),
		]);

		expect(rows.map((row) => row.name)).toEqual(['Catan', 'Root', 'Azul']);
	});
});

describe('weight spread', () => {
	const countsOf = (spread) => spread.map((level) => level.count);
	const weighing = (...weights) => weights.map((bggWeight) => createGame({ bggWeight }));

	it('counts the games of each of the five levels, at their bounds', { tags: ['169UC2'] }, () => {
		const spread = weightSpread(weighing(1.0, 1.5, 1.51, 2.41, 3.41, 4.21, 5.2));

		expect(spread.map((level) => level.label)).toEqual([
			'Apprentice',
			'Journeyman',
			'Adept',
			'Expert',
			'Grandmaster',
		]);
		expect(countsOf(spread)).toEqual([2, 1, 1, 1, 2]);
	});

	it('leaves out a game with no weight', { tags: ['169UC2'] }, () => {
		expect(countsOf(weightSpread(weighing(null, undefined, 2.0)))).toEqual([0, 1, 0, 0, 0]);
	});

	it('sizes each bar against the largest count', { tags: ['169UC2'] }, () => {
		const spread = weightSpread(weighing(1.0, 1.0, 1.0, 1.0, 3.0));

		expect(spread.map((level) => level.share)).toEqual([100, 0, 25, 0, 0]);
	});

	it('gives every bar no length when no game has a weight', { tags: ['169UC2'] }, () => {
		expect(weightSpread([]).map((level) => level.share)).toEqual([0, 0, 0, 0, 0]);
	});
});

describe('games for the latest changes', () => {
	const changedOn = (day, overrides) =>
		createGame({ bggId: 13, lastChangedAt: `2026-12-${String(day).padStart(2, '0')}T12:00:00Z`, ...overrides });

	it('picks only BGG games with a last change date, newest first', { tags: ['169UC3'] }, () => {
		const games = [
			changedOn(1, { name: 'Azul' }),
			changedOn(4, { name: 'By hand', bggId: null }),
			createGame({ bggId: 14, name: 'Never changed', lastChangedAt: null }),
			changedOn(3, { name: 'Catan' }),
		];

		expect(gamesForChanges(games).map((game) => game.name)).toEqual(['Catan', 'Azul']);
	});

	it('picks at most 10', { tags: ['169UC3'] }, () => {
		const games = Array.from({ length: 12 }, (_, index) => changedOn(index + 1));

		const picked = gamesForChanges(games);

		expect(picked).toEqual(games.slice(2).reverse());
	});
});
