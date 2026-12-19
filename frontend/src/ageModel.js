export const AGE_OPTIONS = Object.freeze([2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21]);

export const ageVoteText = (age) => `${age} and up`;

export const boxAgeNote = (game) => (game.minAge ? `The box says ${game.minAge}+` : null);

/** The start of the age sheet: the stored vote is picked, or nothing is. */
export const ageSheetState = (game) => ({ age: game.ownerAgeVote ?? null });

export const pickAge = (state, age) => ({ ...state, age });

/** What the sheet shows for a state: which actions work, and the age on the box. */
export const ageSheetView = (state, game) => ({
	canSave: state.age != null,
	canClear: game.ownerAgeVote != null,
	boxNote: boxAgeNote(game),
});

export const agePayload = (state) => (state.age == null ? null : { ageVote: state.age });
