import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { azulBggId, catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { textThenIcon } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { SyncStatusPanel } from '../../pages/SyncStatusPanel';

const sentence = 'Not synced yet. The last refresh could not refresh 1 game.';
const errorMessage = '1 game could not be refreshed. BGG sent no details for it.';

/** Catan and Azul from BGG, then one refresh run in which Catan changes and BGG leaves Azul out. */
async function seedRefreshWithFailedGame(
	page: Page,
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentGame(collection, request, 'azul', 'Azul');
	await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
	await mockBgg.omitFromThing(azulBggId);
	await runRefresh(dashboard);
	return collection;
}

test.describe('Sync status — a refresh with a failed game is visible', { tag: ['@74IT15'] }, () => {
	test('S1 — a refresh with one failed game shows the count, the amber icon and the error row', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedRefreshWithFailedGame(page, request, mockBgg, jobsDashboard);
		const status = new SyncStatusPanel(page);

		await collection.reload();

		await expect(status.button).toHaveText(textThenIcon('Not synced yet'));
		await expect(status.icon).toHaveAttribute('data-tone', 'amber');
		await expect(status.button).toHaveAttribute('title', sentence);
		await expect(status.button).toHaveAccessibleName(sentence);

		await status.open();

		await expect(status.refresh.result).toHaveText('Succeeded');
		await expect(status.refresh.counts).toHaveText('1 game changed · 1 failed');

		const row = status.newestError();
		await expect(row.root).toContainText(/(?:just now|\d+ minutes? ago)\s*·\s*Refresh/);
		await expect(row.job).toHaveText('Refresh');
		await expect(row.result.filter({ visible: true })).toHaveCount(0);
		await expect(row.message).toHaveText(errorMessage);
		const lines = await row.message.evaluate(
			(element) => element.getBoundingClientRect().height / parseFloat(getComputedStyle(element).fontSize)
		);
		expect(lines, 'The closed message takes one line').toBeLessThan(2);
		await expect(row.showDetails).toHaveAttribute('aria-expanded', 'false');
		await expect(row.failedGames.filter({ visible: true })).toHaveCount(0);

		await row.showDetails.click();

		await expect(row.hideDetails).toHaveAttribute('aria-expanded', 'true');
		await expect(row.failedGames.filter({ visible: true })).toHaveText(['Azul']);
	});

	test('S2 — the error row closes again', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedRefreshWithFailedGame(page, request, mockBgg, jobsDashboard);
		const status = new SyncStatusPanel(page);
		await collection.reload();
		await status.open();
		const row = status.newestError();
		await row.showDetails.click();
		await expect(row.failedGames.filter({ visible: true })).toHaveText(['Azul']);

		await row.hideDetails.click();

		await expect(row.showDetails).toHaveAttribute('aria-expanded', 'false');
		await expect(row.failedGames.filter({ visible: true })).toHaveCount(0);
		await expect(status.panel).toBeVisible();
	});

	test('S3 — a failed game that left the collection shows its BGG id', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedRefreshWithFailedGame(page, request, mockBgg, jobsDashboard);
		const status = new SyncStatusPanel(page);
		await collection.reload();
		await collection.remove('Azul');
		await expect(collection.card('Azul')).toHaveCount(0);

		await collection.reload();
		await status.open();
		const row = status.newestError();
		await row.showDetails.click();

		await expect(row.failedGames.filter({ visible: true })).toHaveText([String(azulBggId)]);
		await expect(status.refresh.counts).toContainText('1 failed');
	});

	test('S4 — the failure stays visible after a reload', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedRefreshWithFailedGame(page, request, mockBgg, jobsDashboard);
		const status = new SyncStatusPanel(page);

		await collection.reload();
		await expect(status.icon).toHaveAttribute('data-tone', 'amber');
		await collection.reload();
		await expect(status.icon).toHaveAttribute('data-tone', 'amber');

		await status.open();

		await expect(status.refresh.counts).toContainText('1 failed');
		await expect(status.newestError().job).toHaveText('Refresh');
	});
});
