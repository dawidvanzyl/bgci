import { describe, expect, it } from 'vitest';
import {
	AGE_OPTIONS,
	agePayload,
	ageSheetState,
	ageSheetView,
	ageVoteText,
	boxAgeNote,
	pickAge,
} from '../src/ageModel.js';
import { clearPayload } from '../src/ratingModel.js';
import { createGame } from './factories/gameFactory.js';

describe('the age sheet options', () => {
	it('are 2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18 and 21 in order', { tags: ['195UC9'] }, () => {
		expect([...AGE_OPTIONS]).toEqual([2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21]);
	});

	it('gives the box note without a full stop when the box age is known', { tags: ['195UC9'] }, () => {
		expect(boxAgeNote(createGame({ minAge: 10 }))).toBe('The box says 10+');
		expect(ageSheetView({ age: null }, createGame({ minAge: 10 })).boxNote).toBe('The box says 10+');
	});

	it('gives no box note when the box age is not known', { tags: ['195UC9'] }, () => {
		expect(ageSheetView({ age: null }, createGame({ minAge: null })).boxNote).toBeNull();
		expect(ageSheetView({ age: null }, createGame({ minAge: 0 })).boxNote).toBeNull();
	});

	it('words an age as the age and up', { tags: ['195UC11'] }, () => {
		expect(ageVoteText(10)).toBe('10 and up');
	});
});

describe('the age sheet state', () => {
	it('starts with the stored vote picked, or nothing', { tags: ['195UC10'] }, () => {
		expect(ageSheetState(createGame({ ownerAgeVote: 12 }))).toEqual({ age: 12 });
		expect(ageSheetState(createGame({ ownerAgeVote: null }))).toEqual({ age: null });
		expect(ageSheetState(createGame())).toEqual({ age: null });
	});

	it('allows Save only with an age and Clear vote only with a stored vote', { tags: ['195UC10'] }, () => {
		const stored = createGame({ ownerAgeVote: 8, minAge: 10 });

		expect(ageSheetView({ age: null }, stored)).toEqual({
			canSave: false,
			canClear: true,
			boxNote: 'The box says 10+',
		});
		expect(ageSheetView(pickAge({ age: null }, 21), createGame({ minAge: 10 }))).toEqual({
			canSave: true,
			canClear: false,
			boxNote: 'The box says 10+',
		});
	});
});

describe('the age payload', () => {
	it('carries the chosen age', { tags: ['195UC10'] }, () => {
		expect(agePayload({ age: 10 })).toEqual({ ageVote: 10 });
	});

	it('is null when no age is chosen', { tags: ['195UC10'] }, () => {
		expect(agePayload({ age: null })).toBeNull();
	});

	it('is the clear flag for a clear', { tags: ['195UC10'] }, () => {
		expect(clearPayload()).toEqual({ clear: true });
	});
});
