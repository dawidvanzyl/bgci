import { expect, test } from '../../fixtures/base';
import { addCatanFromBgg, catanBggId, isAddOf, waitUntilWriteHeld } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Queue BGG writes — adding a game from BGG does not wait for BGG', { tag: ['@86IT1'] }, () => {
	test('S1 — the add answers while BGG holds the write', async ({ page, mockBgg }) => {
		await mockBgg.holdWrites('all');
		const collection = new CollectionPage(page);
		await collection.goto();

		await collection.importFromBgg('catan', 'Catan');
		await waitUntilWriteHeld(mockBgg, 'add', isAddOf(catanBggId));

		await expect(collection.gamePage.heading).toHaveText('Catan');
		await expect(collection.gamePage.status).toHaveText('Pending');
		await collection.backToShelf();
		await expect(collection.card('Catan')).toBeVisible();
		const coverFlag = collection.coverFlag('Catan');
		await expect(coverFlag).toHaveAttribute('data-status', 'pending');
		await expect(coverFlag).toHaveText('Pending');
		await expect(coverFlag).toBeVisible();
		await collection.expectNoWriteWarning();
		await mockBgg.releaseWrites();
	});

	test('S2 — the Pending game is kept after a reload', async ({ page, mockBgg }) => {
		await mockBgg.holdWrites('all');
		const collection = new CollectionPage(page);
		await collection.goto();
		await addCatanFromBgg(collection);
		await waitUntilWriteHeld(mockBgg, 'add', isAddOf(catanBggId));

		await collection.reload();

		await expect(collection.card('Catan')).toBeVisible();
		await expect(collection.coverFlag('Catan')).toHaveAttribute('data-status', 'pending');
		await expect(collection.coverFlag('Catan')).toHaveText('Pending');
		await mockBgg.releaseWrites();
	});
});
