import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import {
	catanBggId,
	catanSeafarersName,
	openCatanExpansions,
	seafarersBggId,
	seedSentExpansion,
	seedSentGame,
} from '../../fixtures/bggSeeds';
import { refreshedRatingLine } from '../../fixtures/ratingLine';
import { CollectionPage } from '../../pages/CollectionPage';

/** Catan and its expansion Seafarers, both from BGG. The page is reloaded and no dialog is open. */
async function seedCatanWithSeafarers(page: Page, request: APIRequestContext): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentExpansion(collection, request, catanSeafarersName);
	await collection.reload();
	return collection;
}

test.describe('BGG refresh — a stored expansion is refreshed', { tag: ['@74IT20'] }, () => {
	test('S1 — a stored expansion gets its new rating', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedCatanWithSeafarers(page, request);
		await mockBgg.setGameMetrics(seafarersBggId, { rating: 8.2 });
		await openCatanExpansions(collection);
		await expect(collection.ownedExpansionRating(catanSeafarersName)).toHaveText('★ 7.4 · 18.4k');

		await runRefresh(jobsDashboard);
		await collection.reload();
		await openCatanExpansions(collection);

		await expect(collection.ownedExpansionRating(catanSeafarersName)).toHaveText('★ 8.2 · 18.4k');
	});

	test('S2 — the parent and the expansion change in the same run', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedCatanWithSeafarers(page, request);
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
		await mockBgg.setGameMetrics(seafarersBggId, { rating: 8.2 });

		await runRefresh(jobsDashboard);
		await collection.reload();

		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 8.4 · 52.9k'));
		await openCatanExpansions(collection);
		await expect(collection.ownedExpansionRating(catanSeafarersName)).toHaveText('★ 8.2 · 18.4k');
	});
});
