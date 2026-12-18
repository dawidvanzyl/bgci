import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { catanSeafarersName, openCatanExpansions, seedSentExpansion, seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

const citiesAndKnightsName = 'Catan: Cities & Knights';
const catanBadge = '★ 7.1 · 52.9k';
/** Star, rating with one decimal, middle dot, compact count. */
const badgePattern = /^\s*★ \d\.\d · \d+(\.\d)?[kM]?\s*$/;

/** Catan and one of its expansions, both from BGG. The page is reloaded and the Shelf shows. */
async function seedCatanWith(page: Page, request: APIRequestContext, expansion: string): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentExpansion(collection, request, expansion);
	await collection.backToShelf();
	await collection.reload();
	return collection;
}

async function openExpansionPage(collection: CollectionPage, name: string): Promise<void> {
	await openCatanExpansions(collection);
	await collection.gamePage.openOwnedExpansion(name);
}

async function expectSeafarersRating(collection: CollectionPage): Promise<void> {
	const rating = collection.gamePage.bggCell('rating');
	await expect(rating).toContainText('7.4');
	await expect(rating).toContainText('18.4k ratings');
}

test.describe('Expansion page — the Rating cell shows the rating count', { tag: ['@155IT3'] }, () => {
	test('S1 — an expansion with a count shows it', async ({ page, request }) => {
		const collection = await seedCatanWith(page, request, catanSeafarersName);

		await openExpansionPage(collection, catanSeafarersName);

		await expectSeafarersRating(collection);
	});

	test('S2 — the count has the compact format of the list view', async ({ page, request }) => {
		const collection = await seedCatanWith(page, request, catanSeafarersName);

		await collection.setShelfView('List');
		await expect(collection.ratingBadge('Catan')).toHaveText(catanBadge);
		await expect(collection.ratingBadge('Catan')).toHaveText(badgePattern);
		await openExpansionPage(collection, catanSeafarersName);

		await expectSeafarersRating(collection);
	});

	test('S3 — an expansion without a count shows the rating only', async ({ page, request }) => {
		const collection = await seedCatanWith(page, request, citiesAndKnightsName);

		await openExpansionPage(collection, citiesAndKnightsName);

		const rating = collection.gamePage.bggCell('rating');
		await expect(rating).toContainText('7.6');
		await expect(rating).not.toContainText('ratings', { useInnerText: true });
	});
});
