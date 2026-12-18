import { describe, expect, it } from 'vitest';
import {
	clearPayload,
	composeRating,
	halfOffered,
	pickWhole,
	ratingPayload,
	ratingSheetState,
	ratingSheetView,
	toggleHalf,
} from '../src/ratingModel.js';
import { createGame } from './factories/gameFactory.js';

describe('the rating sheet state', () => {
	it.each([
		[8.5, { whole: 8, half: true }],
		[8, { whole: 8, half: false }],
		[10, { whole: 10, half: false }],
		[null, { whole: null, half: false }],
		[7.3, { whole: null, half: false }],
	])('starts from a stored rating of %s', { tags: ['192UC11'] }, (ownerRating, expected) => {
		expect(ratingSheetState(createGame({ bggId: 13, ownerRating }))).toEqual(expected);
	});
});

describe('composeRating', () => {
	it('is the whole number plus one half when the half is on', { tags: ['192UC11'] }, () => {
		expect(composeRating({ whole: 8, half: true })).toBe(8.5);
		expect(composeRating({ whole: 8, half: false })).toBe(8);
	});

	it('is nothing before a whole number is picked', { tags: ['192UC13'] }, () => {
		expect(composeRating({ whole: null, half: true })).toBeNull();
	});

	it('is 10 for a half at 10', { tags: ['192UC12'] }, () => {
		expect(composeRating({ whole: 10, half: true })).toBe(10);
	});
});

describe('the half', () => {
	it('is turned off when 10 is picked', { tags: ['192UC12'] }, () => {
		expect(pickWhole({ whole: 9, half: true }, 10)).toEqual({ whole: 10, half: false });
	});

	it('is kept when another whole number is picked', { tags: ['192UC12'] }, () => {
		expect(pickWhole({ whole: 9, half: true }, 8)).toEqual({ whole: 8, half: true });
	});

	it('is offered at 9 and before a whole number is picked, and not at 10', { tags: ['192UC12'] }, () => {
		expect(halfOffered({ whole: 9, half: false })).toBe(true);
		expect(halfOffered({ whole: null, half: false })).toBe(true);
		expect(halfOffered({ whole: 10, half: false })).toBe(false);
	});

	it('flips, and changes nothing at 10', { tags: ['192UC12'] }, () => {
		expect(toggleHalf({ whole: 9, half: false })).toEqual({ whole: 9, half: true });
		expect(toggleHalf({ whole: 10, half: false })).toEqual({ whole: 10, half: false });
	});
});

describe('ratingSheetView', () => {
	const game = (ownerRating) => createGame({ bggId: 13, ownerRating });

	it('shows the composed rating with one decimal', { tags: ['192UC11'] }, () => {
		const view = ratingSheetView({ whole: 8, half: true }, game(null));

		expect(view).toMatchObject({ valueText: '8.5', halfOffered: true, halfOn: true, canSave: true, canClear: false });
	});

	it(
		'cannot save before a whole number is picked, and asks for one when there is no rating',
		{ tags: ['192UC13'] },
		() => {
			const view = ratingSheetView({ whole: null, half: false }, game(null));

			expect(view).toMatchObject({ valueText: 'Pick a number', canSave: false });
		}
	);

	it(
		'shows a rating that is neither a whole number nor a half as it is, and cannot save it',
		{ tags: ['192UC13'] },
		() => {
			const view = ratingSheetView(ratingSheetState(game(7.3)), game(7.3));

			expect(view).toMatchObject({ valueText: '7.3', canSave: false, canClear: true });
		}
	);

	it('hides the half at 10', { tags: ['192UC12'] }, () => {
		expect(ratingSheetView({ whole: 10, half: false }, game(null))).toMatchObject({
			valueText: '10.0',
			halfOffered: false,
		});
	});
});

describe('the payloads', () => {
	it('has no save payload with no whole number', { tags: ['192UC13'] }, () => {
		expect(ratingPayload({ whole: null, half: false })).toBeNull();
	});

	it('sends the composed rating', { tags: ['192UC14'] }, () => {
		expect(ratingPayload({ whole: 7, half: true })).toEqual({ rating: 7.5 });
	});

	it('marks a clear', { tags: ['192UC14'] }, () => {
		expect(clearPayload()).toEqual({ clear: true });
	});
});
