import { expect, test } from '../../fixtures/base';
import {
	addKnownExpansionToCatan,
	isAddOf,
	seafarersBggId,
	seedSentGame,
	waitUntilWriteHeld,
} from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Queue BGG writes — adding an expansion does not wait for BGG', { tag: ['@86IT3'] }, () => {
	test('S1 — add from Known BGG expansions', async ({ page, request, mockBgg }) => {
		const dialogs: string[] = [];
		page.on('dialog', (dialog) => {
			dialogs.push(dialog.message());
			void dialog.dismiss();
		});
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.holdWrites('all');

		await addKnownExpansionToCatan(collection, 'Catan: Seafarers');
		await waitUntilWriteHeld(mockBgg, 'add', isAddOf(seafarersBggId));

		await expect(collection.ownedExpansion('Catan: Seafarers')).toBeVisible();
		await expect(collection.ownedExpansionStatus('Catan: Seafarers')).toHaveText('Pending');
		await expect(collection.gamePage.openExpansionLink('Catan: Seafarers')).toBeVisible();
		await expect(collection.gamePage.expansionsPanel.getByRole('alert')).toHaveCount(0);
		await collection.expectNoWriteWarning();
		expect(dialogs).toEqual([]);
		await mockBgg.releaseWrites();
	});
});
