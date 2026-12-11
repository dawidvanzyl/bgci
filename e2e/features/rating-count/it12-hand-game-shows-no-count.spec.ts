import type { APIRequestContext } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { addCatanFromBgg, handGameName } from '../../fixtures/bggSeeds';
import { addByHand } from '../../fixtures/shelfSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

async function addHandGame(collection: CollectionPage, request: APIRequestContext): Promise<void> {
	await addByHand(request, { name: handGameName, bggRating: 7.5 });
	await collection.goto();
}

test.describe('Rating count — a game added by hand shows no count', { tag: ['@74IT12'] }, () => {
	test("S1 — a hand game's rating badge has no count in any view", async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await addHandGame(collection, request);

		await collection.reload();

		const badge = collection.ratingBadge(handGameName);
		for (const view of ['Covers', 'List'] as const) {
			await test.step(view, async () => {
				await collection.setShelfView(view);
				await expect(badge).toHaveText('★ 7.5');
			});
		}
	});

	test('S2 — the page of a hand game has no count', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await addHandGame(collection, request);

		await collection.openInfo(handGameName);

		const rating = collection.gamePage.fact('rating');
		await expect(rating).toContainText('7.5');
		await expect(rating).not.toContainText('ratings', { useInnerText: true });
		await expect(rating).not.toContainText('updated today', { useInnerText: true });
	});

	test('S3 — a BGG game beside it still shows its count (control)', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await addHandGame(collection, request);
		await addCatanFromBgg(collection);

		await collection.reload();
		await collection.setShelfView('List');

		await expect(collection.ratingBadge('Catan')).toHaveText('★ 7.1 · 52.9k');
		await expect(collection.ratingBadge(handGameName)).toHaveText('★ 7.5');
	});
});
