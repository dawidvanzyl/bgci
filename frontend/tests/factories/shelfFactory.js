import { DEFAULT_FILTERS } from '../../src/shelfFilters.js';

/** The selections of the Shelf, as they are on a first visit. */
export function createShelfUi(overrides = {}) {
	return { ...DEFAULT_FILTERS, sort: 'name', mode: 'base', open: new Set(), ...overrides };
}

/** A flag reader that gives each listed game its flag and every other game none. */
export const flagsOf = (...pairs) => {
	const flags = new Map(pairs.map(([game, flag]) => [game.id, flag]));
	return (game) => flags.get(game.id) ?? null;
};
