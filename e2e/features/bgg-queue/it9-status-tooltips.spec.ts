import { expect, test } from '../../fixtures/base';
import {
	catanSeafarersName,
	holdActionTestAdd,
	isAddOf,
	openCatanExpansions,
	seedFailedGame,
	seedFailedKnownExpansion,
	seedSentExpansion,
	seedSentGame,
	tradersAndBarbariansBggId,
	waitUntilWriteHeld,
} from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

const link = 'View on BoardGameGeek';

const sentences = {
	pending: 'Waiting to be added to your BGG collection',
	sent: 'In your BGG collection',
	failed: 'Adding to your BGG collection failed',
};

const citiesAndKnights = 'Catan: Cities & Knights';
const traders = 'Catan: Traders & Barbarians';

test.describe('Queue BGG writes — the BGG badge tooltip names the status', { tag: ['@86IT9'] }, () => {
	test('S1 — tooltip and accessible name per status', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(120_000);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await seedSentExpansion(collection, request, catanSeafarersName);
		await seedFailedKnownExpansion(collection, request, mockBgg, jobsDashboard, citiesAndKnights);
		await mockBgg.holdWrites('next');
		await collection.addKnownBggExpansion(traders);
		await waitUntilWriteHeld(mockBgg, 'add', isAddOf(tradersAndBarbariansBggId));
		await collection.reload();
		await openCatanExpansions(collection);

		const expected = [
			{ name: traders, sentence: sentences.pending },
			{ name: catanSeafarersName, sentence: sentences.sent },
			{ name: citiesAndKnights, sentence: sentences.failed },
		];
		for (const { name, sentence } of expected) {
			const badge = collection.ownedExpansionBadge(name);
			await expect(badge, name).toHaveAttribute('title', new RegExp(`^${sentence}\\s*\\n\\s*${link}$`));
			await expect(badge, name).toHaveAccessibleName(`BGG: ${sentence}`);
		}
		await mockBgg.releaseWrites();
	});

	test('S2 — BGG unavailable keeps today’s tooltip', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(120_000);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await seedSentExpansion(collection, request, catanSeafarersName);
		await collection.closeModal();
		await seedFailedGame(collection, request, mockBgg, jobsDashboard, 'azul', 'Azul');
		await holdActionTestAdd(collection, mockBgg);

		// The app learns that BGG is down only from a slow background probe, so the page gets the
		// unavailable answer from /api/config, as the other specs do.
		await page.route('**/api/config', async (route) => {
			const response = await route.fetch();
			const config = (await response.json()) as Record<string, unknown>;
			await route.fulfill({
				response,
				json: { ...config, bggReachable: false, bggSearchEnabled: false, bggCollectionEnabled: false },
			});
		});
		await collection.reload();
		await expect(collection.statusBanner).toBeVisible();

		await expect(collection.coverFlag('Action Test')).toHaveAttribute('data-status', 'pending');
		await expect(collection.coverFlag('Azul')).toHaveAttribute('data-status', 'failed');
		await openCatanExpansions(collection);
		const badge = collection.ownedExpansionBadge(catanSeafarersName);
		await expect(badge).toHaveClass(/bgg-badge--disabled/);
		await expect(badge).toHaveAttribute('title', 'BGG unavailable');
		await mockBgg.releaseWrites();
	});
});
