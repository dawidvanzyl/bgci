import { expect, test } from '../../fixtures/base';
import { actionTestBggId, actionTestItem, azulItem, holdActionTestAdd, isAddOf } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Sync job — the sync does not run beside another BGG job', { tag: ['@74IT23'] }, () => {
	test('S1 — the sync reads the BGG collection only after the held add ends', async ({ page, mockBgg }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await holdActionTestAdd(collection, mockBgg);
		// The add job looks the item up before it writes, so the collection must not list Action Test before the write.
		await mockBgg.setCollection([azulItem, actionTestItem]);

		await collection.clickSyncBggAndAwaitNextStep();

		expect((await mockBgg.report()).collectionReads).toEqual([]);
		await collection.expectSyncRunning();
		await expect(collection.card('Azul')).toHaveCount(0);

		await mockBgg.releaseWrites();
		await expect(collection.card('Azul')).toBeVisible();
		await collection.expectSyncIdle();

		const adds = await mockBgg.attempts('add', isAddOf(actionTestBggId));
		expect(adds.map((attempt) => attempt.outcome)).toEqual(['accepted']);
		const addEndedAt = adds[0].endedAt!;
		const { collectionReads } = await mockBgg.report();
		expect(collectionReads.length).toBeGreaterThan(0);
		expect(collectionReads.filter((read) => read.at < addEndedAt)).toEqual([]);
	});

	test('S2 — with no held write, the sync reads the collection at once', async ({ page, mockBgg }) => {
		await mockBgg.setCollection([azulItem]);
		const collection = new CollectionPage(page);
		await collection.goto();

		await collection.sync();

		await collection.expectSyncIdle();
		await expect(collection.card('Azul')).toBeVisible();
		expect((await mockBgg.report()).collectionReads.map((read) => read.subtype).sort()).toEqual([
			'boardgame',
			'boardgameexpansion',
		]);
	});
});
