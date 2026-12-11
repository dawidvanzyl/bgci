import { expect, test } from '../../fixtures/base';
import { azulItem, seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

const handGame = 'Shelf Copy Game';

test.describe('Sync job — the sync job removes sent games that left BGG', { tag: ['@74IT2'] }, () => {
	test('S1 — a sent game added by a BGG search leaves after the sync', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');

		await collection.clickSyncBgg();

		await expect(collection.syncButton).toHaveText('Syncing…');
		await expect(collection.card('Catan')).toHaveCount(0);
		await expect(collection.emptyState).toBeVisible();
		await collection.expectSyncIdle();

		await collection.reload();
		await expect(collection.emptyState).toBeVisible();
		await expect(collection.card('Catan')).toHaveCount(0);
	});

	test('S2 — a game the sync added leaves when BGG stops listing it', async ({ page, mockBgg }) => {
		await mockBgg.setCollection([azulItem]);
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.clickSyncBgg();
		await expect(collection.card('Azul')).toBeVisible();
		await collection.expectSyncIdle();
		await mockBgg.setCollection([]);

		await collection.sync();

		await collection.expectSyncIdle();
		await expect(collection.card('Azul')).toHaveCount(0);
		await expect(collection.emptyState).toBeVisible();

		await collection.reload();
		await expect(collection.emptyState).toBeVisible();
		await expect(collection.card('Azul')).toHaveCount(0);
	});

	test('S3 — the sync keeps a game added by hand', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: handGame });
		await expect(collection.card(handGame)).toBeVisible();
		await seedSentGame(collection, request, 'catan', 'Catan');

		await collection.sync();

		await collection.expectSyncIdle();
		await expect(collection.card('Catan')).toHaveCount(0);
		await expect(collection.card(handGame)).toBeVisible();

		await collection.reload();
		await expect(collection.card(handGame)).toBeVisible();
		await expect(collection.card('Catan')).toHaveCount(0);
	});
});
