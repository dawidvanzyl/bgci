import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, handGameName, seedSentGame } from '../../fixtures/bggSeeds';
import { addByHand } from '../../fixtures/shelfSeeds';
import { nextRunPattern, recentTime, statusWithoutIcon } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import { SyncStatusPanel } from '../../pages/SyncStatusPanel';

const synced = statusWithoutIcon('Synced');

/** One succeeded membership sync of an empty BGG collection, started with Sync BGG. */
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
		const status = new SyncStatusPanel(page);

		await collection.reload();

		await expect(status.button).toHaveText(synced);
		await expect(status.icon).toHaveCount(0);
		await expect(status.button).not.toHaveAttribute('title');

		await status.open();

		await expect(status.membership.result).toHaveText('Succeeded');
		await expect(status.membership.runTime).toHaveText(recentTime);
		await expect(status.membership.root).toContainText(/Succeeded\s*·\s*(?:just now|\d+ minutes? ago)/);
		await expect(status.membership.schedule).toBeVisible();
		await expect(status.membership.nextRun).toHaveText(nextRunPattern);
		await expect(status.refresh.result).toHaveText('Succeeded');
		await expect(status.refresh.runTime).toHaveText(recentTime);
		await expect(status.refresh.counts).toHaveText('1 game changed · 0 failed');
		await expect(status.refresh.nextRun).toHaveText(nextRunPattern);
		await expect(status.membership.message.filter({ visible: true })).toHaveCount(0);
		await expect(status.refresh.message.filter({ visible: true })).toHaveCount(0);
		await expect(status.noErrors).toHaveText('No errors.');
	});

	test('S2 — the status text shows in both Shelf views', async ({ page, request }) => {
		// An empty shelf has no view controls.
		await addByHand(request, { name: handGameName });
		const collection = await seedSucceededSync(page);
		const status = new SyncStatusPanel(page);
		await expect(status.button).toHaveText(synced);
		const text = (await status.button.innerText()).trim();

		for (const view of ['Covers', 'List'] as const) {
			await collection.setShelfView(view);

			await expect(status.button, `The status shows in the ${view} view`).toBeVisible();
			await expect(status.button).toHaveText(text);
			const statusBox = await collection.box(status.button);
			const syncBox = await collection.box(collection.syncButton);
			expect(statusBox.right, `The status is left of Sync BGG in the ${view} view`).toBeLessThanOrEqual(syncBox.left);
		}

		await status.open();

		await expect(status.membership.root).toContainText('Membership sync');
		await expect(status.membership.result).toHaveText('Succeeded');
	});

	test('S3 — the panel opens under the text and closes on an outside click', async ({ page }) => {
		const collection = await seedSucceededSync(page);
		const status = new SyncStatusPanel(page);
		await expect(status.button).toHaveText(synced);

		await status.button.click();

		await expect(status.dialog).toBeVisible();
		await expect(status.button).toHaveAttribute('aria-expanded', 'true');
		await expect(status.headings).toHaveText(['Membership sync', 'Refresh', 'Recent errors']);
		const panelBox = await collection.box(status.panel);
		const buttonBox = await collection.box(status.button);
		const wrapperBox = await collection.box(status.buttonWrapper);
		expect(panelBox.width).toBeCloseTo(400, 0);
		expect(panelBox.top).toBeGreaterThanOrEqual(buttonBox.bottom - 0.5);
		expect(Math.abs(panelBox.right - wrapperBox.right), 'The panel is right-aligned').toBeLessThanOrEqual(1);

		await status.clickOutside();

		await expect(status.panel).toBeHidden();
		await expect(status.button).toHaveAttribute('aria-expanded', 'false');
	});
});
