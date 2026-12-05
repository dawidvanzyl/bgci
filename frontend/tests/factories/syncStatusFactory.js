export function createSyncStatus(overrides = {}) {
	return {
		state: 'ended',
		trigger: 'manual',
		result: 'succeeded',
		startedAt: '2026-12-01T04:00:00+00:00',
		endedAt: '2026-12-01T04:00:05+00:00',
		error: null,
		...overrides,
	};
}
