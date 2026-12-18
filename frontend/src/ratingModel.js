import { ratingText } from './gameModel.js';

export const RATING_WHOLES = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

const TOP = RATING_WHOLES[RATING_WHOLES.length - 1];
const NOTHING_PICKED_TEXT = 'Pick a number';

/** The start of the rating sheet: a stored whole number or half is picked, any other rating leaves nothing picked. */
export function ratingSheetState(game) {
	const rating = game.ownerRating;
	if (rating == null || !Number.isInteger(rating * 2)) return { whole: null, half: false };
	const whole = Math.floor(rating);
	return { whole, half: rating > whole };
}

export const halfOffered = (state) => state.whole !== TOP;

export const pickWhole = (state, whole) => ({ whole, half: whole === TOP ? false : state.half });

export const toggleHalf = (state) => (halfOffered(state) ? { ...state, half: !state.half } : state);

export function composeRating(state) {
	if (state.whole == null) return null;
	return state.half && halfOffered(state) ? state.whole + 0.5 : state.whole;
}

/** What the sheet shows for a state: the value line, the half toggle and which actions work. */
export function ratingSheetView(state, game) {
	const composed = composeRating(state);
	const shown = composed ?? game.ownerRating;
	return {
		valueText: shown == null ? NOTHING_PICKED_TEXT : ratingText(shown),
		halfOffered: halfOffered(state),
		halfOn: state.half,
		canSave: composed != null,
		canClear: game.ownerRating != null,
	};
}

export function ratingPayload(state) {
	const rating = composeRating(state);
	return rating == null ? null : { rating };
}

export const clearPayload = () => ({ clear: true });
