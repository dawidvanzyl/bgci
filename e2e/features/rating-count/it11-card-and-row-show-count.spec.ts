import { expect, test } from '../../fixtures/base';
import {
	addCatanFromBgg,
	catanSeafarersName,
	openCatanExpansions,
	seedSentExpansion,
	seedSentGame,
} from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

const countTitle = '52.9k ratings';

test.describe('Rating count — the rating badge shows the count of a BGG game', { tag: ['@74IT11'] }, () => {
	test("S1 — the large card's rating badge gets the count title and keeps its text", async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addCatanFromBgg(collection);

		await collection.reload();
		await collection.setView('Large icons');

		const badge = collection.ratingBadge('Catan');
		await expect(badge).toHaveAttribute('title', countTitle);
		await expect(badge).toHaveText('★ 7.1');
	});

	test("S2 — the list row's rating badge holds the count", async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addCatanFromBgg(collection);

		await collection.reload();
		await collection.setView('List');

		const badge = collection.ratingBadge('Catan');
		await expect(badge).toHaveText('★ 7.1 · 52.9k');
		await expect(badge).toHaveAttribute('title', countTitle);
		await expect(collection.card('Catan')).not.toContainText('512', { useInnerText: true });
	});

	test('S3 — medium, small and details views follow the same rule', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addCatanFromBgg(collection);
		await collection.reload();
		const badge = collection.ratingBadge('Catan');

		await collection.setView('Medium icons');
		await expect(badge).toHaveText('★ 7.1');
		await expect(badge).toHaveAttribute('title', countTitle);

		await collection.setView('Small icons');
		await expect(badge).toHaveText('7.1');
		await expect(badge).toHaveAttribute('title', countTitle);

		await collection.setView('Details');
		await expect(badge).toHaveText('★ 7.1 · 52.9k');
		await expect(badge).toHaveAttribute('title', countTitle);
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
		await collection.setView('List');

		await expect(collection.ratingBadge('Catan')).toHaveText('★ 7.1 · 52.9k');
	});
});
