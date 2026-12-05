import { expect, test } from '../../fixtures/base';
import { nextRunPattern } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import { SyncStatusPanel } from '../../pages/SyncStatusPanel';

test.describe('Sync status — no sync or refresh run yet', { tag: ['@74IT17'] }, () => {
	test('S1 — no runs yet', async ({ page }) => {
		const collection = new CollectionPage(page);
		const status = new SyncStatusPanel(page);

		await collection.goto();

		await expect(status.button).toHaveText('Not synced yet');
		await expect(status.icon).toHaveCount(0);
		await expect(status.button).not.toHaveAttribute('title');

		await status.open();

		await expect(status.membership.noRun).toHaveText('No run yet');
		await expect(status.membership.result.filter({ visible: true })).toHaveCount(0);
		await expect(status.membership.schedule).toBeVisible();
		await expect(status.membership.nextRun).toHaveText(nextRunPattern);
		await expect(status.refresh.noRun).toHaveText('No run yet');
		await expect(status.refresh.result.filter({ visible: true })).toHaveCount(0);
		await expect(status.refresh.counts.filter({ visible: true })).toHaveCount(0);
		await expect(status.refresh.nextRun).toHaveText(nextRunPattern);
		await expect(status.noErrors).toHaveText('No errors.');
		await expect(status.errorRows).toHaveCount(0);
		await expect(status.showAllButton).toHaveCount(0);
	});

	test('S2 — an empty collection does not hide the status', async ({ page }) => {
		const collection = new CollectionPage(page);
		const status = new SyncStatusPanel(page);

		await collection.goto();

		await expect(collection.emptyState).toBeVisible();
		await expect(status.button).toHaveText('Not synced yet');
		await expect(status.button).toBeVisible();
		await expect(collection.syncButton).toBeVisible();
		const statusBox = await collection.box(status.button);
		const syncBox = await collection.box(collection.syncButton);
		expect(statusBox.right, 'The status is left of Sync BGG').toBeLessThanOrEqual(syncBox.left);
		expect(statusBox.top, 'The status is beside Sync BGG').toBeLessThan(syncBox.bottom);
		expect(statusBox.bottom).toBeGreaterThan(syncBox.top);
	});
});
