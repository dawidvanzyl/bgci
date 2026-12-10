import { expect, test } from '../../fixtures/base';
import {
	catanSeafarersName,
	isAddOf,
	openCatanExpansions,
	seedFailedKnownExpansion,
	seedSentExpansion,
	seedSentGame,
	tradersAndBarbariansBggId,
	waitUntilWriteHeld,
} from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

const citiesAndKnights = 'Catan: Cities & Knights';
const traders = 'Catan: Traders & Barbarians';

test.describe('Queue BGG writes — the expansion status chip names the status', { tag: ['@86IT9'] }, () => {
	test('S1 — the status word per status', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(120_000);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await seedSentExpansion(collection, request, catanSeafarersName);
		await seedFailedKnownExpansion(collection, request, mockBgg, jobsDashboard, citiesAndKnights);
		await mockBgg.holdWrites('next');
		await collection.addKnownBggExpansion(traders);
		await waitUntilWriteHeld(mockBgg, 'add', isAddOf(tradersAndBarbariansBggId));
		await collection.backToShelf();
		await collection.reload();
		await openCatanExpansions(collection);

		await expect(collection.ownedExpansionStatus(traders)).toHaveText('Pending');
		await expect(collection.ownedExpansionStatus(catanSeafarersName)).toHaveText('Sent');
		await expect(collection.ownedExpansionStatus(citiesAndKnights)).toHaveText('Failed');
		await mockBgg.releaseWrites();
	});
});
