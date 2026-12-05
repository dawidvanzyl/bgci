export function isSyncFinished(status) {
	return status === null || status.state === 'ended';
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
