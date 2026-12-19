import { describe, expect, it } from 'vitest';
import { clearPayload } from '../src/ratingModel.js';
import { WEIGHT_OPTIONS, pickLevel, weightPayload, weightSheetState, weightSheetView } from '../src/weightModel.js';
import { createGame } from './factories/gameFactory.js';

describe('the weight sheet options', () => {
	it('reads 1 · Apprentice to 5 · Grandmaster in order', { tags: ['194UC9'] }, () => {
		expect(WEIGHT_OPTIONS).toEqual([
			{ level: 1, text: '1 · Apprentice' },
			{ level: 2, text: '2 · Journeyman' },
			{ level: 3, text: '3 · Adept' },
			{ level: 4, text: '4 · Expert' },
			{ level: 5, text: '5 · Grandmaster' },
		]);
	});
});

describe('the weight sheet state', () => {
	it('starts with the stored vote picked, or nothing', { tags: ['194UC10'] }, () => {
		expect(weightSheetState(createGame({ ownerWeightVote: 4 }))).toEqual({ level: 4 });
		expect(weightSheetState(createGame({ ownerWeightVote: null }))).toEqual({ level: null });
		expect(weightSheetState(createGame())).toEqual({ level: null });
	});

	it('allows Save only with a level and Clear vote only with a stored vote', { tags: ['194UC10'] }, () => {
		const game = createGame({ ownerWeightVote: 2 });

		expect(weightSheetView({ level: null }, game)).toEqual({ canSave: false, canClear: true });
		expect(weightSheetView(pickLevel({ level: null }, 5), createGame())).toEqual({ canSave: true, canClear: false });
	});
});

describe('the weight payload', () => {
	it('carries the chosen level', { tags: ['194UC10'] }, () => {
		expect(weightPayload({ level: 3 })).toEqual({ weightVote: 3 });
	});

	it('is null when no level is picked', { tags: ['194UC10'] }, () => {
		expect(weightPayload({ level: null })).toBeNull();
	});

	it('uses the clear flag for a clear', { tags: ['194UC10'] }, () => {
		expect(clearPayload()).toEqual({ clear: true });
	});
});
