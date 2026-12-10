import type { APIRequestContext } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import {
	gameIdOf,
	isAddOf,
	openCatanExpansions,
	seedFailedKnownExpansion,
	seedSentExpansion,
	seedSentGame,
	tradersAndBarbariansBggId,
	waitUntilWriteHeld,
} from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { addByHand, phoneViewport } from '../../fixtures/shelfSeeds';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';

const sent = 'Catan: Seafarers';
const failed = 'Catan: Cities & Knights';
const pending = 'Catan: Traders & Barbarians';
const hand = 'House Rules Pack';

/** Four expansions of Catan, and Catan's page open after a reload. Returns the id of the hand expansion. */
async function seedExpansions(
	collection: CollectionPage,
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<string> {
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentExpansion(collection, request, sent);
	await seedFailedKnownExpansion(collection, request, mockBgg, dashboard, failed);
	const handId = await addByHand(request, { name: hand, parentGameId: await gameIdOf(request, 'Catan') });
	await mockBgg.holdWrites('next');
	await collection.addKnownBggExpansion(pending);
	await waitUntilWriteHeld(mockBgg, 'add', isAddOf(tradersAndBarbariansBggId));
	await collection.backToShelf();
	await collection.reload();
	await openCatanExpansions(collection);
	return handId;
}

test.describe('Queue BGG writes — expansion rows show their BGG status', { tag: ['@86IT8'] }, () => {
	test('S1 — each row shows its own status', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(120_000);
		const collection = new CollectionPage(page);

		const handId = await seedExpansions(collection, request, mockBgg, jobsDashboard);

		await expect(collection.ownedExpansionStatus(sent)).toHaveText('Sent');
		await expect(collection.ownedExpansionStatus(failed)).toHaveText('Failed');
		await expect(collection.ownedExpansionStatus(pending)).toHaveText('Pending');

		await page.setViewportSize(phoneViewport);

		await expect(collection.gamePage.ownedRow(handId)).toBeVisible();
		await expect(collection.gamePage.ownedDot(handId)).toBeHidden();
		await mockBgg.releaseWrites();
	});
});
