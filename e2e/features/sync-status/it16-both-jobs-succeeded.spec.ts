import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { nextRunPattern, recentRunPattern } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import { PulsePage } from '../../pages/PulsePage';

/** One succeeded membership sync of an empty BGG collection, started with Sync now. */
async function seedSucceededSync(page: Page): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await collection.clickSyncBgg();
	await collection.expectSyncIdle();
	return collection;
}

test.describe('Sync status — a sync and a refresh that succeeded', { tag: ['@74IT16'] }, () => {
	test('S1 — both jobs succeeded', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedSucceededSync(page);
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
		await runRefresh(jobsDashboard);
		const pulse = new PulsePage(page);

		await collection.reload();
		await pulse.open();

		for (const job of [pulse.collectionSync, pulse.gameRefresh]) {
			await expect(job.state).toHaveText('Up to date');
			await expect(job.root).toHaveAttribute('data-level', 'ok');
			await expect(job.lastRun).toHaveText(recentRunPattern);
			await expect(job.nextRun).toHaveText(nextRunPattern);
			await expect(job.schedule).toContainText(/daily at \d{2}:\d{2} UTC/);
		}
		await expect(pulse.collectionSync.result).toHaveText('Manual run');
		await expect(pulse.gameRefresh.result).toHaveText('1 changed, 0 not read');
		await expect(pulse.allClear).toHaveText('All clear.');
	});

	test('S3 — Pulse opens from the tab bar with the two job panels side by side', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		const pulse = new PulsePage(page);

		await pulse.open();

		await expect(pulse.heading).toBeAttached();
		await expect(pulse.collectionSync.root).toBeVisible();
		await expect(pulse.gameRefresh.root).toBeVisible();
		const syncBox = await collection.box(pulse.collectionSync.root);
		const refreshBox = await collection.box(pulse.gameRefresh.root);
		expect(syncBox.right, 'Collection sync is left of Game refresh').toBeLessThanOrEqual(refreshBox.left);
		expect(Math.abs(syncBox.top - refreshBox.top), 'The tops of the panels are level').toBeLessThanOrEqual(1);
	});
});
