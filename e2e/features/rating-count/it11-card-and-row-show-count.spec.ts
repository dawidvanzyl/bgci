import { expect, test } from '../../fixtures/base';
import {
	addCatanFromBgg,
	catanSeafarersName,
	openCatanExpansions,
	seedSentExpansion,
	seedSentGame,
} from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

const countLine = '★ 7.1 · 52.9k';

test.describe('Rating count — the rating badge shows the count of a BGG game', { tag: ['@74IT11'] }, () => {
	test("S1 — the cover card's rating line holds the count", async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addCatanFromBgg(collection);

		await collection.reload();
		await collection.setShelfView('Covers');

		await expect(collection.ratingBadge('Catan')).toHaveText(countLine);
	});

	test("S2 — the list row's rating line holds the count", async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addCatanFromBgg(collection);

		await collection.reload();
		await collection.setShelfView('List');

		await expect(collection.ratingBadge('Catan')).toHaveText(countLine);
		await expect(collection.card('Catan')).not.toContainText('512', { useInnerText: true });
	});

	test('S4 — an owned expansion row from BGG shows the count and gets the count title', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await seedSentExpansion(collection, request, catanSeafarersName);

		await collection.reload();
		await openCatanExpansions(collection);

		const badge = collection.ownedExpansionRating(catanSeafarersName);
		await expect(badge).toHaveAttribute('title', '18.4k ratings');
		await expect(badge).toHaveText('★ 7.4 · 18.4k');
	});

	test('S5 — the count survives a reload', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addCatanFromBgg(collection);

		await collection.reload();
		await collection.reload();
		await collection.setShelfView('List');

		await expect(collection.ratingBadge('Catan')).toHaveText(countLine);
	});
});
