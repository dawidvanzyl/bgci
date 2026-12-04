import { expect, test } from '../../fixtures/base';
import { actionTestItem, azulItem, holdActionTestAdd } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Sync job — Sync BGG waits for the job that adds games', { tag: ['@74IT1'] }, () => {
	test('S1 — the sync adds a game that is only on BGG', async ({ page, mockBgg }) => {
		await mockBgg.setCollection([azulItem]);
		const collection = new CollectionPage(page);
		await collection.goto();
		await expect(collection.card('Azul')).toHaveCount(0);
		await expect(collection.emptyState).toBeVisible();

		await collection.clickSyncBgg();

		await collection.expectSyncRunning();
		await expect(collection.card('Azul')).toBeVisible();
		await expect(collection.emptyState).toBeHidden();
		await collection.expectSyncIdle();

		await collection.reload();
		await expect(collection.card('Azul')).toBeVisible();
	});

	test('S2 — the button waits for the job, not for the request', async ({ page, mockBgg }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await holdActionTestAdd(collection, mockBgg);
		// The add job looks the item up before it writes, so the collection must not list Action Test before the write.
		await mockBgg.setCollection([azulItem, actionTestItem]);

		await collection.clickSyncBggAndAwaitNextStep();

		await collection.expectSyncRunning();
		await expect(collection.card('Azul')).toHaveCount(0);

		await mockBgg.releaseWrites();

		await expect(collection.card('Azul')).toBeVisible();
		await collection.expectSyncIdle();
	});

	test('S3 — a second sync does not add the game twice', async ({ page, mockBgg }) => {
		await mockBgg.setCollection([azulItem]);
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.clickSyncBgg();
		await expect(collection.card('Azul')).toBeVisible();
		await collection.expectSyncIdle();

		await collection.sync();

		await collection.expectSyncIdle();
		await expect(collection.card('Azul')).toHaveCount(1);

		await collection.reload();
		await expect(collection.card('Azul')).toHaveCount(1);
	});
});
