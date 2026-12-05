import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { catanSeafarersName, openCatanExpansions, seedSentExpansion, seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

const citiesAndKnightsName = 'Catan: Cities & Knights';
const catanBadge = '★ 7.1 · 52.9k';
const seafarersBadge = '★ 7.4 · 18.4k';
/** Star, rating with one decimal, middle dot, compact count. */
const badgePattern = /^\s*★ \d\.\d · \d+(\.\d)?[kM]?\s*$/;

/** Catan and one of its expansions, both from BGG. The page is reloaded and no dialog is open. */
async function seedCatanWith(page: Page, request: APIRequestContext, expansion: string): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentExpansion(collection, request, expansion);
	await collection.reload();
	return collection;
}

test.describe('Expansions tab — the rating badge shows the rating count', { tag: ['@155IT3'] }, () => {
	test('S1 — an expansion with a count shows it in the badge', async ({ page, request }) => {
		const collection = await seedCatanWith(page, request, catanSeafarersName);

		await openCatanExpansions(collection);

		const badge = collection.ownedExpansionRating(catanSeafarersName);
		await expect(badge).toHaveText(seafarersBadge);
		await expect(badge).toHaveAttribute('title', '18.4k ratings');
	});

	test('S2 — the same format as the list and details views', async ({ page, request }) => {
		const collection = await seedCatanWith(page, request, catanSeafarersName);

		await collection.setView('List');
		await expect(collection.ratingBadge('Catan')).toHaveText(catanBadge);
		await expect(collection.ratingBadge('Catan')).toHaveText(badgePattern);
		await collection.setView('Details');
		await expect(collection.ratingBadge('Catan')).toHaveText(catanBadge);
		await openCatanExpansions(collection);

		const badge = collection.ownedExpansionRating(catanSeafarersName);
		await expect(badge).toHaveText(badgePattern);
		await expect(badge).toHaveText(seafarersBadge);
	});

	test('S3 — an expansion without a count shows the rating only', async ({ page, request }) => {
		const collection = await seedCatanWith(page, request, citiesAndKnightsName);

		await openCatanExpansions(collection);

		const badge = collection.ownedExpansionRating(citiesAndKnightsName);
		await expect(badge).toHaveText('★ 7.6');
		await expect(badge).not.toContainText('·');
		await expect(badge).not.toHaveAttribute('title');
	});
});
