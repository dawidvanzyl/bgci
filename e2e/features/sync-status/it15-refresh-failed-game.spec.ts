import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { azulBggId, catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { PulsePage } from '../../pages/PulsePage';

const notRead = '1 game not read';
const staleSentence = 'Azul has old BGG values';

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
	test('S1 — a refresh with one failed game shows the count and lists the game', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedRefreshWithFailedGame(page, request, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);

		await collection.reload();
		await pulse.open();

		await expect(pulse.gameRefresh.state).toHaveText(notRead);
		await expect(pulse.gameRefresh.root).toHaveAttribute('data-level', 'warn');
		await expect(pulse.gameRefresh.result).toHaveText('1 changed, 1 not read');
		await expect(pulse.item(staleSentence)).toHaveAttribute('data-kind', 'stale');
		await expect(pulse.item(staleSentence)).toContainText('Last refresh could not read it.');
	});

	test('S3 — the count stays after the failed game left the collection', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedRefreshWithFailedGame(page, request, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);
		await collection.reload();
		await collection.remove('Azul');
		await expect(collection.card('Azul')).toHaveCount(0);

		await collection.reload();
		await pulse.open();

		await expect(pulse.gameRefresh.state).toHaveText(notRead);
		await expect(pulse.gameRefresh.result).toHaveText(/1 not read\s*$/);
	});

	test('S4 — the failure stays visible after a reload', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedRefreshWithFailedGame(page, request, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);

		await collection.reload();
		await collection.reload();
		await pulse.open();

		await expect(pulse.gameRefresh.state).toHaveText(notRead);
		await expect(pulse.item(staleSentence)).toBeVisible();
	});
});
