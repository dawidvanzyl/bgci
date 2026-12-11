import { describe, expect, it } from 'vitest';
import {
	buildShelf,
	countLine,
	expansionSummary,
	factsLine,
	groupExpansions,
	initials,
	ratingLine,
	shelfCount,
	shortName,
	sortGames,
	tileClass,
	unmatchedIds,
	weightTag,
} from '../src/shelfModel.js';
import { createGame } from './factories/gameFactory.js';
import { createShelfUi, flagsOf } from './factories/shelfFactory.js';

const base = (name, overrides) => createGame({ name, ...overrides });
const expansion = (parent, name, overrides) =>
	createGame({ name: `${parent.name}: ${name}`, parentGameId: parent.id, ...overrides });
const noFlags = flagsOf();
const names = (games) => games.map((game) => game.name);

describe('expansionSummary', () => {
	const catan = base('Catan');
	const failed = expansion(catan, 'Cities');
	const pending = expansion(catan, 'Traders');
	const sent = expansion(catan, 'Seafarers');

	it('counts the expansions, dots the problems and rolls them up', { tags: ['164UC1'] }, () => {
		const flagOf = flagsOf([failed, 'failed'], [pending, 'pending']);

		const summary = expansionSummary([pending, sent, failed], flagOf);

		expect(summary.count).toBe(3);
		expect(summary.minis.map(({ status }) => status)).toEqual(['pending', null, 'failed']);
		expect(summary.rollup).toEqual([
			{ status: 'failed', n: 1 },
			{ status: 'pending', n: 1 },
		]);
		expect([summary.worst, summary.problemCount]).toEqual(['failed', 2]);
	});

	it('lists old values last and leaves out games added by hand', { tags: ['164UC1'] }, () => {
		const flagOf = flagsOf([failed, 'hand'], [pending, 'stale'], [sent, 'pending']);

		const summary = expansionSummary([failed, pending, sent], flagOf);

		expect(summary.rollup.map(({ status }) => status)).toEqual(['pending', 'stale']);
		expect(summary.minis[0].status).toBeNull();
	});

	it('shows at most five mini covers', { tags: ['164UC19'] }, () => {
		const kids = Array.from({ length: 7 }, (_, index) => expansion(catan, `Part ${index}`));

		expect(expansionSummary(kids, noFlags).minis).toHaveLength(5);
	});
});

describe('groupExpansions', () => {
	const harbour = base('Harbour');
	const lantern = base('Lantern');
	const meadow = base('Meadow');
	const storm = expansion(harbour, 'Storm', { bggRating: 6 });
	const market = expansion(harbour, 'Market', { bggRating: 8 });
	const ferry = expansion(lantern, 'Ferry');
	const lost = createGame({ name: 'Lost Mines', parentGameId: 'gone' });
	const games = [lantern, lost, storm, meadow, ferry, harbour, market];

	it('groups the expansions by base game in the active sort', { tags: ['164UC2'] }, () => {
		const groups = groupExpansions(games, createShelfUi({ mode: 'expansions', sort: 'rating' }), noFlags);

		expect(groups.map((group) => group.base?.name ?? null)).toEqual(['Harbour', 'Lantern', null]);
		expect(names(groups[0].kids)).toEqual(['Harbour: Market', 'Harbour: Storm']);
		expect([groups[0].shown, groups[0].total]).toEqual([2, 2]);
		expect(names(groups[2].kids)).toEqual(['Lost Mines']);
	});

	it('leaves out a base game with no matching expansion', { tags: ['164UC2'] }, () => {
		const groups = groupExpansions(games, createShelfUi({ mode: 'expansions', q: 'storm' }), noFlags);

		expect(groups).toHaveLength(1);
		expect([groups[0].shown, groups[0].total]).toEqual([1, 2]);
	});
});

describe('buildShelf', () => {
	const harbour = base('Harbour');
	const storm = expansion(harbour, 'Storm');
	const market = expansion(harbour, 'Market');
	const meadow = base('Meadow');
	const games = [meadow, harbour, storm, market];

	it('opens the family when only an expansion matches', { tags: ['164UC3'] }, () => {
		const ui = createShelfUi({ q: 'storm' });

		const rows = buildShelf(games, ui, noFlags);

		expect(rows).toHaveLength(1);
		expect(rows[0].open).toBe(true);
		expect(names(rows[0].matchingKids)).toEqual(['Harbour: Storm']);
		expect([...rows[0].dimmedIds]).toEqual([market.id]);
		expect(countLine(shelfCount(games, ui, noFlags), 'desktop')).toBe('1 base game · 1 expansion match');
	});

	it('names the expansions to dim only while a filter is on', { tags: ['164UC20'] }, () => {
		expect([...unmatchedIds([storm, market], createShelfUi({ q: 'storm' }), noFlags)]).toEqual([market.id]);
		expect(unmatchedIds([storm, market], createShelfUi(), noFlags).size).toBe(0);
	});

	it('keeps families closed with no filter and opens each one in Families', { tags: ['164UC21'] }, () => {
		const openRows = (ui) => buildShelf(games, ui, noFlags).map((row) => row.open);

		expect(openRows(createShelfUi())).toEqual([false, false]);
		expect(openRows(createShelfUi({ mode: 'families' }))).toEqual([true, false]);
		expect(openRows(createShelfUi({ open: new Set([harbour.id]) }))).toEqual([true, false]);
	});
});

describe('shelfCount', () => {
	const harbour = base('Harbour');
	const storm = expansion(harbour, 'Storm');
	const market = expansion(harbour, 'Market');
	const lost = createGame({ name: 'Storm Mines', parentGameId: 'gone' });
	const games = [harbour, storm, market, lost, base('Meadow')];

	it('counts matching base games and expansions without a base game in Games', { tags: ['164UC8'] }, () => {
		const count = shelfCount(games, createShelfUi({ q: 'storm' }), noFlags);

		expect(count.shown).toBe(2);
		expect(countLine(count, 'desktop')).toBe('1 base game · 2 expansions match');
	});

	it('counts every matching expansion in Expansions', { tags: ['164UC8'] }, () => {
		const count = shelfCount(games, createShelfUi({ q: 'storm', mode: 'expansions' }), noFlags);

		expect(count.shown).toBe(2);
		expect(countLine(count, 'desktop')).toBe('2 of 3 expansions');
	});

	it('uses the singular for one and says games on a phone', { tags: ['164UC22'] }, () => {
		const one = shelfCount([harbour, storm], createShelfUi(), noFlags);

		expect(countLine(one, 'desktop')).toBe('1 base game · 1 expansion');
		expect(countLine(one, 'phone')).toBe('1 game · 1 expansion');
		expect(countLine({ scope: 'expansions', shown: 1, total: 1 }, 'phone')).toBe('1 of 1 expansion');
	});
});

describe('card values', () => {
	it('shortens an expansion name only after its base game name', { tags: ['164UC23'] }, () => {
		const catan = base('Catan');

		expect(shortName(expansion(catan, 'Seafarers'), catan)).toBe('Seafarers');
		expect(shortName(createGame({ name: 'Catanimals' }), catan)).toBe('Catanimals');
		expect(shortName(createGame({ name: 'Catan: Lost' }), null)).toBe('Catan: Lost');
	});

	it('takes up to two initials', { tags: ['164UC24'] }, () => {
		expect(initials('seven wonders duel')).toBe('SW');
		expect(initials('Catan: & Knights')).toBe('CK');
	});

	it('picks one of the eight tile colours from the name', { tags: ['164UC24'] }, () => {
		// A = 65, so the hash is 65 and the class number is 1
		expect(tileClass('A')).toBe('tile-1');
		expect(tileClass('Catan')).toMatch(/^tile-[0-7]$/);
	});

	it('leaves out a fact with no value', { tags: ['164UC25'] }, () => {
		const full = createGame({ year: 1995, minPlayers: 3, maxPlayers: 4, playTimeMinutes: 90 });
		const sparse = createGame({ year: null, minPlayers: 2, maxPlayers: 2, playTimeMinutes: null });

		expect(factsLine(full)).toEqual(['1995', '3–4 pl', '90 min']);
		expect(factsLine(sparse)).toEqual(['2 pl']);
	});

	it('shows the rating with its count and when it changed today', { tags: ['164UC26'] }, () => {
		const now = new Date(2026, 11, 4, 12);
		const game = createGame({ bggRating: 7.1, bggRatingCount: 52900, lastChangedAt: new Date(2026, 11, 4, 1) });

		expect(ratingLine(game, now)).toEqual({ text: '★ 7.1 · 52.9k', updatedToday: true });
		expect(ratingLine(createGame({ bggRating: null }), now)).toBeNull();
	});

	it('shows the weight figure only while sorting by weight', { tags: ['164UC27'] }, () => {
		const game = createGame({ bggWeight: 2.3 });

		expect(weightTag(game, 'name')).toEqual({
			label: 'Journeyman',
			figure: null,
			title: 'BGG weight 2.30 / 5 · Journeyman (1.51–2.40)',
		});
		expect(weightTag(game, 'weight').figure).toBe('2.3');
		expect(weightTag(createGame({ bggWeight: null }), 'weight')).toBeNull();
	});
});

describe('sortGames', () => {
	const a = createGame({ name: 'A', bggRating: 6, bggWeight: null, addedAt: '2026-01-01T00:00:00Z' });
	const b = createGame({ name: 'B', bggRating: 8, bggWeight: 2, addedAt: '2026-03-01T00:00:00Z' });
	const c = createGame({ name: 'C', bggRating: null, bggWeight: 4, addedAt: '2026-02-01T00:00:00Z' });
	const flagOf = flagsOf([c, 'failed'], [b, 'hand']);

	it.each([
		['name', ['A', 'B', 'C']],
		['rating', ['B', 'A', 'C']],
		['weight', ['C', 'B', 'A']],
		['added', ['B', 'C', 'A']],
		['problems', ['C', 'B', 'A']],
	])('orders by %s', { tags: ['164UC28'] }, (sortKey, expected) => {
		expect(names(sortGames([c, a, b], sortKey, flagOf))).toEqual(expected);
	});
});
