import { describe, expect, it, vi } from 'vitest';
import { isSyncFinished, syncFailureMessage, waitForSyncEnd } from '../src/syncStatus.js';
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

describe('syncFailureMessage', () => {
	it('says that a failed sync failed and to try again later', { tags: ['141UC9'] }, () => {
		const status = createSyncStatus({ result: 'failed', error: 'Response status code 401' });

		expect(syncFailureMessage(status)).toBe('Sync failed. Try Sync BGG again later.');
	});

	it('says that a stopped sync failed because BGG was unavailable', { tags: ['141UC9'] }, () => {
		const status = createSyncStatus({ result: 'stopped', error: 'BGG was unavailable: No answer from BGG.' });

		expect(syncFailureMessage(status)).toBe(
			'Sync failed because BGG was unavailable. It runs again later, or try Sync BGG when BGG is back.'
		);
	});

	it.each([createSyncStatus(), null])('gives no message when nothing failed', { tags: ['141UC9'] }, (status) => {
		expect(syncFailureMessage(status)).toBeNull();
	});
});
