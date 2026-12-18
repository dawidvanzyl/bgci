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

/** Catan and its expansion Seafarers, both from BGG. The page is reloaded and the Shelf shows. */
async function seedCatanWithSeafarers(page: Page, request: APIRequestContext): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentExpansion(collection, request, catanSeafarersName);
	await collection.backToShelf();
	await collection.reload();
	return collection;
}

async function openSeafarersPage(collection: CollectionPage): Promise<void> {
	await openCatanExpansions(collection);
	await collection.gamePage.openOwnedExpansion(catanSeafarersName);
}

async function expectSeafarersRating(collection: CollectionPage, rating: string): Promise<void> {
	await expect(collection.gamePage.bggCell('rating')).toContainText(rating);
	await expect(collection.gamePage.bggCell('rating')).toContainText('18.4k ratings');
}

test.describe('BGG refresh — a stored expansion is refreshed', { tag: ['@74IT20'] }, () => {
	test('S1 — a stored expansion gets its new rating', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedCatanWithSeafarers(page, request);
		await mockBgg.setGameMetrics(seafarersBggId, { rating: 8.2 });
		await openSeafarersPage(collection);
		await expectSeafarersRating(collection, '7.4');
		await collection.backToShelf();

		await runRefresh(jobsDashboard);
		await collection.reload();
		await openSeafarersPage(collection);

		await expectSeafarersRating(collection, '8.2');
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
		await openSeafarersPage(collection);
		await expectSeafarersRating(collection, '8.2');
	});
});
