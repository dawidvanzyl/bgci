import { describe, expect, it } from 'vitest';
import { TABS, routeOf } from '../src/router.js';

describe('routeOf', () => {
	it.each(['shelf', 'find', 'pulse', 'charts'])('gives each tab its own address: %s', { tags: ['164UC14'] }, (tab) => {
		expect(routeOf(`#/${tab}`)).toEqual({ tab });
	});

	it.each(['', '#', '#/', '#/nothing', '#/game', '#/game/'])(
		'opens the Shelf for the address "%s"',
		{ tags: ['164UC14'] },
		(hash) => {
			expect(routeOf(hash)).toEqual({ tab: 'shelf' });
		}
	);

	it.each([
		['#/game/42', '42'],
		['#/game/a%20b', 'a b'],
		['#/game/100%', '100%'],
	])('opens the page of a game for "%s", under the Shelf tab', { tags: ['165UC14'] }, (hash, gameId) => {
		expect(routeOf(hash)).toEqual({ tab: 'shelf', gameId });
	});

	it('names the heading of each tab page', { tags: ['164UC15'] }, () => {
		expect(TABS.map((tab) => tab.heading)).toEqual(['Shelf', 'Find a game', 'Pulse', 'Charts']);
	});
});
