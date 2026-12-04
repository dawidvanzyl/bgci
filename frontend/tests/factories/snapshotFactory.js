/**
 * Builds a valid snapshot as the history endpoint returns it. State only the fields that matter to
 * the behaviour under test.
 */
export function createSnapshot(overrides = {}) {
	return {
		takenAt: '2026-01-01T12:00:00Z',
		bggRating: 7.1,
		bggWeight: 2.3,
		bggRatingCount: 52900,
		bggRank: 512,
		...overrides,
	};
}

/** Builds `count` snapshots newest first, one day apart. */
export function createHistory(count) {
	return Array.from({ length: count }, (_, index) =>
		createSnapshot({ takenAt: new Date(Date.UTC(2026, 0, count - index, 12)).toISOString() })
	);
}
