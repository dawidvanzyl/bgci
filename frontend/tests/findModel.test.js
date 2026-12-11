import { describe, expect, it } from 'vitest';
import { BggAddRefusedError } from '../src/bggRefusal.js';
import { addFailureText, canSearch, handAddPayload, resultRows } from '../src/findModel.js';
import { addLabel } from '../src/findMarkup.js';
import { createGame } from './factories/gameFactory.js';
import { createSearchResult } from './factories/searchResultFactory.js';

describe('resultRows', () => {
	it('marks only the owned result and keeps the order of the search', { tags: ['167UC1'] }, () => {
		const results = [
			createSearchResult({ bggId: 30 }),
			createSearchResult({ bggId: 13 }),
			createSearchResult({ bggId: 20 }),
		];

		const rows = resultRows(results, [createGame({ bggId: 13 }), createGame()]);

		expect(rows.map((row) => [row.bggId, row.owned])).toEqual([
			[30, false],
			[13, true],
			[20, false],
		]);
	});

	it('leaves out the rating, weight level and expansion tag that a result does not hold', { tags: ['167UC2'] }, () => {
		const [row] = resultRows([createSearchResult()], []);

		expect(row).toMatchObject({ rating: null, weightLevel: null, isExpansion: false });
	});

	it('gives the level name of a known weight', { tags: ['167UC3'] }, () => {
		const [row] = resultRows([createSearchResult({ weight: 2.9 })], []);

		expect(row.weightLevel).toBe('Adept');
	});
});

describe('canSearch', () => {
	it('searches only from two characters, not counting the spaces around them', { tags: ['167UC4'] }, () => {
		expect(['', '   ', 'c', ' c ', 'ca', ' catan '].map(canSearch)).toEqual([false, false, false, false, true, true]);
	});
});

describe('handAddPayload', () => {
	const emptyFields = { name: 'Ferry Lines', year: '', playTime: '', minPlayers: '', maxPlayers: '', weight: '' };

	it('sends the trimmed name and the numbers of the six fields, and nothing else', { tags: ['167UC5'] }, () => {
		const payload = handAddPayload({
			name: '  Quillmaker Guild ',
			year: '2019',
			playTime: '75',
			minPlayers: '2',
			maxPlayers: '5',
			weight: '2.75',
		});

		expect(payload).toStrictEqual({
			name: 'Quillmaker Guild',
			year: 2019,
			playTimeMinutes: 75,
			minPlayers: 2,
			maxPlayers: 5,
			bggWeight: 2.75,
		});
	});

	it('sends null for a number field that is left empty', { tags: ['167UC5'] }, () => {
		expect(handAddPayload(emptyFields)).toStrictEqual({
			name: 'Ferry Lines',
			year: null,
			playTimeMinutes: null,
			minPlayers: null,
			maxPlayers: null,
			bggWeight: null,
		});
	});
});

describe('addFailureText', () => {
	it('gives the refusal sentence with the name of the game', { tags: ['167UC6'] }, () => {
		expect(addFailureText(new BggAddRefusedError('Catan'))).toBe(
			'"Catan" can\'t be added yet. Removing it from your BGG collection isn\'t finished. Try again later.'
		);
	});

	it('gives a fixed sentence for any other failure', { tags: ['167UC6'] }, () => {
		expect(addFailureText(new Error('boom'))).toBe(
			'The game was not added. Check that the app is running, then try again.'
		);
	});

	it('names an expansion in both sentences', () => {
		expect(addFailureText(new BggAddRefusedError('Catan: Seafarers'), { expansion: true })).toBe(
			'The expansion "Catan: Seafarers" can\'t be added yet. Removing it from your BGG collection isn\'t finished. Try again later.'
		);
		expect(addFailureText(new Error('boom'), { expansion: true })).toBe(
			'The expansion was not added. Check that the app is running, then try again.'
		);
	});
});

describe('addLabel', () => {
	it('says Add Expansion for an expansion and Add for a base game', () => {
		expect(addLabel({ isExpansion: true })).toBe('Add Expansion');
		expect(addLabel({ isExpansion: false })).toBe('Add');
	});
});
