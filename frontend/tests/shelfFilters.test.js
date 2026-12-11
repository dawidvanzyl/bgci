import { describe, expect, it } from 'vitest';
import {
	activeFilters,
	clearAll,
	clearFilters,
	filterCount,
	matchesFilters,
	removeFilter,
	toggleLevel,
} from '../src/shelfFilters.js';
import { createGame } from './factories/gameFactory.js';
import { createShelfUi } from './factories/shelfFactory.js';

describe('matchesFilters', () => {
	const game = createGame({ name: 'Catan', bggId: 13, bggWeight: 2.3, playTimeMinutes: 90 });
	const filters = createShelfUi({
		q: 'cat',
		players: 3,
		time: 90,
		source: 'bgg',
		levels: new Set(['journeyman', 'expert']),
	});

	it('matches a game that meets every active filter', { tags: ['164UC6'] }, () => {
		expect(matchesFilters(game, filters, null)).toBe(true);
	});

	it.each([
		['the search text', { q: 'azul' }],
		['the player count', { players: 6 }],
		['the play time', { time: 60 }],
		['the source', { source: 'hand' }],
		['the weight levels', { levels: new Set(['apprentice']) }],
	])('does not match a game that misses %s', { tags: ['164UC6'] }, (_, change) => {
		expect(matchesFilters(game, { ...filters, ...change }, null)).toBe(false);
	});

	it('matches any of several weight levels', { tags: ['164UC6'] }, () => {
		const expert = { ...game, bggWeight: 4.0 };

		expect(matchesFilters(expert, filters, null)).toBe(true);
	});

	it('never matches a game with no weight while a level is pressed', { tags: ['164UC6'] }, () => {
		const pressed = createShelfUi({ levels: new Set(['apprentice']) });

		expect(matchesFilters(createGame({ bggWeight: null }), pressed, null)).toBe(false);
	});

	it.each([
		['failed', true],
		['pending', true],
		['stale', true],
		['hand', false],
		[null, false],
	])('counts the flag %s as needing attention: %s', { tags: ['164UC16'] }, (flag, expected) => {
		expect(matchesFilters(createGame(), createShelfUi({ source: 'problem' }), flag)).toBe(expected);
	});
});

describe('active filters', () => {
	const filters = createShelfUi({
		q: 'cat',
		sort: 'rating',
		players: 2,
		time: 60,
		source: 'problem',
		levels: new Set(['expert', 'apprentice']),
	});

	it('lists one removable chip for each filter', { tags: ['164UC7'] }, () => {
		expect(filterCount(filters)).toBe(5);
		expect(activeFilters(filters)).toEqual([
			{ key: 'players', label: '2 players' },
			{ key: 'time', label: '≤ 60 min' },
			{ key: 'src', label: 'Needs attention' },
			{ key: 'level-apprentice', label: 'Apprentice' },
			{ key: 'level-expert', label: 'Expert' },
		]);
	});

	it('removes only the weight level of the removed chip', { tags: ['164UC7'] }, () => {
		const next = removeFilter(filters, 'level-expert');

		expect([...next.levels]).toEqual(['apprentice']);
		expect(filterCount(next)).toBe(4);
		expect([...filters.levels]).toEqual(['expert', 'apprentice']);
	});

	it.each([
		['players', 'players', null],
		['time', 'time', null],
		['src', 'source', 'all'],
	])('removes the %s filter', { tags: ['164UC7'] }, (key, field, expected) => {
		expect(removeFilter(filters, key)[field]).toBe(expected);
	});

	it('clears every filter and keeps the search text and the sort', { tags: ['164UC17'] }, () => {
		const next = clearFilters(filters);

		expect(filterCount(next)).toBe(0);
		expect([next.q, next.sort]).toEqual(['cat', 'rating']);
		expect(clearAll(filters).q).toBe('');
	});

	it('presses and releases a weight level', { tags: ['164UC18'] }, () => {
		const pressed = toggleLevel(createShelfUi(), 'adept');

		expect([...pressed.levels]).toEqual(['adept']);
		expect(toggleLevel(pressed, 'adept').levels.size).toBe(0);
	});
});
