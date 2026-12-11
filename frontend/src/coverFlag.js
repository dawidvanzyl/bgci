export const FLAG_WORDS = Object.freeze({
	failed: 'Failed',
	pending: 'Pending',
	stale: 'Old values',
	hand: 'By hand',
});

/** The flags that mark a problem, worst first. */
export const PROBLEM_FLAGS = Object.freeze(['failed', 'pending', 'stale']);

export const isProblem = (flag) => PROBLEM_FLAGS.includes(flag);

export function coverFlag(game, freshness) {
	if (game.bggStatus === 'failed') return 'failed';
	if (game.bggStatus === 'pending') return 'pending';
	if (freshness === 'stale') return 'stale';
	return freshness === 'hand' ? 'hand' : null;
}
