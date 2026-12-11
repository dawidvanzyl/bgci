import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { actionTestItem, holdActionTestAdd, jobTimeoutMs } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { runScheduledSyncUntilGivenUp, waitForSyncToGiveUp } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { PulsePage } from '../../pages/PulsePage';

const failedState = 'Last run failed';
const manualFailure = 'Manual run · Could not read your BGG collection.';

/** A sync started with Sync now that cannot read the collection, with every attempt failed. */
async function seedFailedManualSync(
	page: Page,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<CollectionPage> {
	await mockBgg.setCollectionReadError(true);
	const collection = new CollectionPage(page);
	await collection.goto();
	await collection.clickSyncBgg();
	await waitForSyncToGiveUp(dashboard);
	await collection.expectSyncIdle();
	return collection;
}

test.describe('Sync status — a manual sync that cannot read the collection', { tag: ['@74IT19'] }, () => {
	test('S1 — a manual sync that cannot read the collection fails quietly', async ({ page, mockBgg }) => {
		await mockBgg.setCollectionReadError(true);
		const collection = new CollectionPage(page);
		const pulse = new PulsePage(page);
		await collection.goto();

		await collection.clickSyncBgg();
		await collection.expectSyncRunning();
		await collection.expectSyncIdle();
		await pulse.open();

		await expect(pulse.collectionSync.state).toHaveText(failedState);
		await expect(pulse.collectionSync.result).toHaveText(manualFailure);
		await expect(pulse.root).not.toContainText(/Data at the root level|Line \d+, position \d+|Exception/, {
			useInnerText: true,
		});
	});

	test('S2 — the failure survives a reload', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedFailedManualSync(page, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);

		await collection.reload();
		await pulse.open();

		await expect(pulse.collectionSync.state).toHaveText(failedState);
		await expect(pulse.collectionSync.result).toContainText('Manual run');
	});

	test('S3 — while the next manual sync runs, Pulse keeps the failed run; then it updates', async ({
		page,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedFailedManualSync(page, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);
		await mockBgg.setCollectionReadError(false);
		await holdActionTestAdd(collection, mockBgg);
		// The add job looks the item up before it writes, so the collection must not list Action Test before the write.
		await mockBgg.setCollection([actionTestItem]);

		await collection.clickSyncBggAndAwaitNextStep();
		await pulse.open();

		await expect(pulse.syncNow).toHaveText('Syncing…');
		await expect(pulse.syncNow).toBeDisabled();
		await expect(pulse.collectionSync.state).toHaveText('Running now');
		await expect(pulse.collectionSync.result).toHaveText(manualFailure);

		await mockBgg.releaseWrites();

		await expect(pulse.collectionSync.state).toHaveText('Up to date', { timeout: jobTimeoutMs });
		await expect(pulse.collectionSync.result).toHaveText('Manual run');
	});

	test('S4 — a scheduled sync is labelled as a scheduled run', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		await mockBgg.setCollectionReadError(true);
		await runScheduledSyncUntilGivenUp(jobsDashboard);
		const pulse = new PulsePage(page);
		await new CollectionPage(page).goto();

		await pulse.open();

		await expect(pulse.collectionSync.result).toHaveText('Scheduled run · Could not read your BGG collection.');
	});
});
