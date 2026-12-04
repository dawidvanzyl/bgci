const FAILURE_MESSAGES = {
	failed: 'Sync failed. Try Sync BGG again later.',
	stopped: 'Sync failed because BGG was unavailable. It runs again later, or try Sync BGG when BGG is back.',
};

export function isSyncFinished(status) {
	return status === null || status.state === 'ended';
}

export function syncFailureMessage(status) {
	return status?.state === 'ended' ? (FAILURE_MESSAGES[status.result] ?? null) : null;
}

const delay = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

export async function waitForSyncEnd(fetchStatus, { delayMs = 1000, sleep = delay } = {}) {
	let status = await fetchStatus();
	while (!isSyncFinished(status)) {
		await sleep(delayMs);
		status = await fetchStatus();
	}
	return status;
}
