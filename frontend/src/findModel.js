import { BggAddRefusedError, refusedAddMessage } from './bggRefusal.js';
import { decimalOrNull, wholeOrNull } from './helpers.js';
import { weightLevel } from './weightLevels.js';

const MIN_QUERY_LENGTH = 2;

export function resultRows(results, games) {
	const owned = new Set(games.map((game) => game.bggId).filter(Boolean));
	return results.map(({ bggId, name, year, rating, weight, isExpansion, thumbnailUrl }) => ({
		bggId,
		name,
		year,
		rating: rating ?? null,
		weightLevel: weight ? weightLevel(weight).label : null,
		isExpansion: Boolean(isExpansion),
		coverImageUrl: thumbnailUrl ?? null,
		owned: owned.has(bggId),
	}));
}

export const canSearch = (query) => query.trim().length >= MIN_QUERY_LENGTH;

export const handAddPayload = (fields) => ({
	name: fields.name.trim(),
	year: wholeOrNull(fields.year),
	playTimeMinutes: wholeOrNull(fields.playTime),
	minPlayers: wholeOrNull(fields.minPlayers),
	maxPlayers: wholeOrNull(fields.maxPlayers),
	bggWeight: decimalOrNull(fields.weight),
});

export const alreadyOwnedMessage = (name) => `${name} is already in your collection.`;

export const addFailureText = (error, { expansion = false } = {}) =>
	error instanceof BggAddRefusedError
		? refusedAddMessage(error.gameName, { expansion })
		: `The ${expansion ? 'expansion' : 'game'} was not added. Check that the app is running, then try again.`;

export const noMatchText = (query) => `No BGG game matches “${query.trim()}”.`;
