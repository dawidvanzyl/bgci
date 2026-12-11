let nextBggId = 1000;

/** Builds a BGG search result as the API returns it. State only the fields that matter to the behaviour under test. */
export function createSearchResult(overrides = {}) {
	const bggId = nextBggId++;
	return { bggId, name: `Result ${bggId}`, year: 2000, thumbnailUrl: null, ...overrides };
}
