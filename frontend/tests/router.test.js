import { describe, expect, it } from 'vitest';
import { TABS, routeOf } from '../src/router.js';

describe('routeOf', () => {
	it.each(['shelf', 'find', 'pulse', 'charts'])('gives each tab its own address: %s', (tab) => {
		expect(routeOf(`#/${tab}`)).toEqual({ tab });
	});

	it.each(['', '#', '#/', '#/nothing', '#/game/42'])('opens the Shelf for the address "%s"', (hash) => {
		expect(routeOf(hash)).toEqual({ tab: 'shelf' });
	});

	it('names the heading of each tab page', () => {
		expect(TABS.map((tab) => tab.heading)).toEqual(['Shelf', 'Find a game', 'Pulse', 'Charts']);
	});
});
