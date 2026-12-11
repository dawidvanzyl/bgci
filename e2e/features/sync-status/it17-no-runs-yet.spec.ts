import { expect, test } from '../../fixtures/base';
import { jobTimeoutMs } from '../../fixtures/bggSeeds';
import { nextRunPattern } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import { PulsePage } from '../../pages/PulsePage';

test.describe('Sync status — no sync or refresh run yet', { tag: ['@74IT17'] }, () => {
	test('S1 — no runs yet', async ({ page }) => {
		const collection = new CollectionPage(page);
		const pulse = new PulsePage(page);
		await collection.goto();

		await pulse.open();

		for (const job of [pulse.collectionSync, pulse.gameRefresh]) {
			await expect(job.state).toHaveText('No runs yet');
			await expect(job.lastRun).toHaveText('never');
			await expect(job.nextRun).toHaveText(nextRunPattern);
			await expect(job.result).toBeHidden();
		}
		await expect(pulse.allClear).toHaveText('All clear.');
	});

	test('S2 — the empty Shelf imports the BGG collection', async ({ page }) => {
		const collection = new CollectionPage(page);
		const pulse = new PulsePage(page);
		await collection.goto();
		await expect(collection.emptyState).toBeVisible();
		await expect(collection.importButton).toHaveRole('button');
		await expect(collection.importButton).toHaveAccessibleName('Import from BGG');

		await collection.importButton.click();
		await pulse.open();

		await expect(pulse.collectionSync.state).toHaveText('Up to date', { timeout: jobTimeoutMs });
		await expect(pulse.collectionSync.result).toHaveText('Manual run');
	});
});
