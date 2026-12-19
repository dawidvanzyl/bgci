import { WEIGHT_LEVELS, weightVoteText } from './weightLevels.js';

export const WEIGHT_OPTIONS = Object.freeze(
	WEIGHT_LEVELS.map((_, index) => Object.freeze({ level: index + 1, text: weightVoteText(index + 1) }))
);

/** The start of the weight sheet: the stored vote is picked, or nothing is. */
export const weightSheetState = (game) => ({ level: game.ownerWeightVote ?? null });

export const pickLevel = (state, level) => ({ ...state, level });

/** What the sheet shows for a state: which actions work. */
export const weightSheetView = (state, game) => ({
	canSave: state.level != null,
	canClear: game.ownerWeightVote != null,
});

export const weightPayload = (state) => (state.level == null ? null : { weightVote: state.level });
