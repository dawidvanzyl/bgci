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

export function createJobsStatus({ sync = createSyncRun(), refresh = createRefreshRun() } = {}) {
	return {
		membershipSync: { lastRun: sync, nextRunAt: '2026-12-05T04:00:00+00:00' },
		refresh: { lastRun: refresh, nextRunAt: '2026-12-05T04:30:00+00:00' },
		recentErrors: [],
		errorCount: 0,
	};
}
