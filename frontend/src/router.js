const tab = (key, label, heading) => Object.freeze({ key, label, heading });

export const TABS = Object.freeze([
	tab('shelf', 'Shelf', 'Shelf'),
	tab('find', 'Find', 'Find a game'),
	tab('pulse', 'Pulse', 'Pulse'),
	tab('charts', 'Charts', 'Charts'),
]);

const GAME_PREFIX = '#/game/';

function decoded(text) {
	try {
		return decodeURIComponent(text);
	} catch {
		return text;
	}
}

/** The tab of an address. The address of a game also gives its id, and the Shelf tab stays the active one. */
export function routeOf(hash) {
	if (hash.startsWith(GAME_PREFIX) && hash.length > GAME_PREFIX.length) {
		return { tab: 'shelf', gameId: decoded(hash.slice(GAME_PREFIX.length)) };
	}
	const found = TABS.find((candidate) => `#/${candidate.key}` === hash);
	return { tab: found ? found.key : 'shelf' };
}
