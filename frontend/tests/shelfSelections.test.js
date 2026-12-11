import { describe, expect, it } from 'vitest';
import { fromSaved, toSaved } from '../src/shelfSelections.js';
import { createShelfUi } from './factories/shelfFactory.js';

const defaults = {
	sort: 'name',
	players: null,
	time: null,
	source: 'all',
	levels: [],
	mode: 'base',
	desktopView: 'covers',
	phoneView: 'list',
};

describe('saved selections', () => {
	it('keeps sort, filters, mode and views, but not the search text or the open families', { tags: ['164UC29'] }, () => {
		const ui = createShelfUi({
			q: 'cat',
			sort: 'added',
			players: 2,
			time: 45,
			source: 'hand',
			levels: new Set(['adept']),
			mode: 'families',
			desktopView: 'list',
			phoneView: 'covers',
			open: new Set(['game-1']),
		});

		const saved = toSaved(ui);

		expect(saved).not.toHaveProperty('q');
		expect(saved).not.toHaveProperty('open');
		expect(fromSaved(JSON.stringify(saved))).toEqual(saved);
	});

	it.each([null, '', 'not json', 'null', '7'])(
		'gives the defaults for the stored text %s',
		{ tags: ['164UC30'] },
		(text) => {
			expect(fromSaved(text)).toEqual(defaults);
		}
	);

	it('replaces each unknown or mistyped value with its default', { tags: ['164UC30'] }, () => {
		const text = JSON.stringify({
			sort: 'year',
			players: '2',
			time: 50,
			source: ['bgg'],
			levels: 'adept',
			mode: 'all',
			desktopView: 'details',
			phoneView: 1,
		});

		expect(fromSaved(text)).toEqual(defaults);
		expect(fromSaved('{"levels":["expert","mythic"]}').levels).toEqual(['expert']);
	});
});
