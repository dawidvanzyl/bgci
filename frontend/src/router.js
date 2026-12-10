const tab = (key, label, heading) => Object.freeze({ key, label, heading });

export const TABS = Object.freeze([
	tab('shelf', 'Shelf', 'Shelf'),
	tab('find', 'Find', 'Find a game'),
	tab('pulse', 'Pulse', 'Pulse'),
	tab('charts', 'Charts', 'Charts'),
]);

export function routeOf(hash) {
	const found = TABS.find((candidate) => `#/${candidate.key}` === hash);
	return { tab: found ? found.key : 'shelf' };
}
