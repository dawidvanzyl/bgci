import { describe, expect, it, vi } from 'vitest';
import { isSyncFinished, waitForSyncEnd } from '../src/syncStatus.js';
import { createSyncStatus } from './factories/syncStatusFactory.js';

const unfinished = (state) => createSyncStatus({ state, result: null, endedAt: null });

describe('isSyncFinished', () => {
	it.each(['queued', 'running'])('counts a %s sync as not finished', { tags: ['141UC8'] }, (state) => {
		expect(isSyncFinished(unfinished(state))).toBe(false);
	});

	it('counts an ended sync as finished', { tags: ['141UC8'] }, () => {
		expect(isSyncFinished(createSyncStatus())).toBe(true);
	});

	it('counts no run at all as finished', { tags: ['141UC8'] }, () => {
		expect(isSyncFinished(null)).toBe(true);
	});
});

describe('waitForSyncEnd', () => {
	it('asks again after each delay until the sync ends', { tags: ['141UC8'] }, async () => {
		const ended = createSyncStatus();
		const fetchStatus = vi
			.fn()
			.mockResolvedValueOnce(unfinished('queued'))
			.mockResolvedValueOnce(unfinished('running'))
			.mockResolvedValueOnce(ended);
		const sleep = vi.fn().mockResolvedValue();

		await expect(waitForSyncEnd(fetchStatus, { sleep })).resolves.toBe(ended);

		expect(fetchStatus).toHaveBeenCalledTimes(3);
		expect(sleep.mock.calls).toEqual([[1000], [1000]]);
	});
});
