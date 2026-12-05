export function createSyncRun(overrides = {}) {
	return { endedAt: '2026-12-04T10:00:00+00:00', result: 'succeeded', message: null, manual: false, ...overrides };
}

export function createRefreshRun(overrides = {}) {
	return {
		endedAt: '2026-12-04T07:00:00+00:00',
		result: 'succeeded',
		message: null,
		changed: 0,
		failed: 0,
		failedGames: [],
		...overrides,
	};
}

export function createJobsStatus({ sync = createSyncRun(), refresh = createRefreshRun(), errors = [] } = {}) {
	return {
		membershipSync: { lastRun: sync, nextRunAt: '2026-12-05T04:00:00+00:00' },
		refresh: { lastRun: refresh, nextRunAt: '2026-12-05T04:30:00+00:00' },
		recentErrors: errors,
		errorCount: errors.length,
	};
}

export function createSyncError(overrides = {}) {
	return {
		endedAt: '2026-12-04T10:00:00+00:00',
		job: 'membershipSync',
		manual: false,
		result: 'failed',
		message: 'The sync failed.',
		failedGames: [],
		...overrides,
	};
}

export const createSyncErrors = (count) =>
	Array.from({ length: count }, (_, index) => createSyncError({ endedAt: `2026-12-0${index + 1}T04:00:00+00:00` }));
