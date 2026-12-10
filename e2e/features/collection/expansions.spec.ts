import type { APIRequestContext } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { addByHand } from '../../fixtures/shelfSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

const base = 'Lighthouse Keeper';
const handExpansion = 'Stormy Seas Pack';

/** A game added by hand with one expansion added by hand. Returns the id of the expansion. */
async function seedHandExpansion(request: APIRequestContext): Promise<string> {
	const parentGameId = await addByHand(request, { name: base });
	return addByHand(request, { name: handExpansion, parentGameId });
}

/** The base game card counts the expansion, and the expansion has no card of its own. */
async function expectOnTheStrip(collection: CollectionPage, parent: string, expansion: string): Promise<void> {
	await expect(collection.expansionBadge(parent)).toHaveText('1 expansion');
	await expect(collection.card(expansion)).toHaveCount(0);
}

async function expectPageOfHandExpansion(collection: CollectionPage, id: string): Promise<void> {
	await collection.gamePage.goto(id);
	await expect(collection.gamePage.heading).toHaveText(handExpansion);
	await expect(collection.gamePage.parentLink).toHaveAccessibleName(`Expansion of ${base}`);
}

async function addSeafarersToImportedCatan(collection: CollectionPage): Promise<void> {
	await collection.importFromBgg('catan', 'Catan');
	await expect(collection.card('Catan')).toBeVisible();
	await collection.openInfo('Catan');
	await collection.addKnownBggExpansion('Catan: Seafarers');
	await collection.backToShelf();
}

/** Catan's page shows Seafarers as an owned known expansion, with its status chip and Open. */
async function expectOwnedSeafarers(collection: CollectionPage): Promise<void> {
	await collection.openInfo('Catan');
	await expect(collection.ownedExpansion('Catan: Seafarers')).toBeVisible();
	await expect(collection.ownedExpansionStatus('Catan: Seafarers')).toBeVisible();
	await expect(collection.gamePage.openExpansionLink('Catan: Seafarers')).toBeVisible();
}

test.describe('Expansions — user adds an owned expansion to a game', { tag: ['@61IT6'] }, () => {
	test('S1 — an expansion of a game added by hand', async ({ page, request }) => {
		const id = await seedHandExpansion(request);
		const collection = new CollectionPage(page);
		await collection.goto();

		await expectOnTheStrip(collection, base, handExpansion);
		await expectPageOfHandExpansion(collection, id);
	});

	test('S2 — known BGG expansion on a BGG game', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();

		await addSeafarersToImportedCatan(collection);

		await expectOnTheStrip(collection, 'Catan', 'Catan: Seafarers');
		await expectOwnedSeafarers(collection);
	});

	test('S3 — the expansion count is per parent', async ({ page, request }) => {
		await seedHandExpansion(request);
		await addByHand(request, { name: 'Orchard Party' });
		const collection = new CollectionPage(page);

		await collection.goto();

		await expect(collection.expansionBadge(base)).toHaveText('1 expansion');
		await expect(collection.card('Orchard Party')).toBeVisible();
		await expect(collection.expansionBadge('Orchard Party')).toHaveCount(0);
	});
});

test.describe('Expansions — owned expansions persist after a reload', { tag: ['@61IT7'] }, () => {
	test('S1 — an expansion of a game added by hand after reload', async ({ page, request }) => {
		const id = await seedHandExpansion(request);
		const collection = new CollectionPage(page);
		await collection.goto();

		await collection.reload();

		await expectOnTheStrip(collection, base, handExpansion);
		await expectPageOfHandExpansion(collection, id);
	});

	test('S2 — BGG expansion after reload', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addSeafarersToImportedCatan(collection);

		await collection.reload();

		await expectOnTheStrip(collection, 'Catan', 'Catan: Seafarers');
		await expectOwnedSeafarers(collection);
	});
});
