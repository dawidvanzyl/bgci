import { expect, test } from '../../fixtures/base';
import { handGameName, seedSentGame } from '../../fixtures/bggSeeds';
import { addByHand } from '../../fixtures/shelfSeeds';
import { CollectionPage } from '../../pages/CollectionPage';
import { HistoryPanel } from '../../pages/HistoryPanel';

test.describe('Metric history — a game added by hand has no History section', { tag: ['@74IT9'] }, () => {
	test("S1 — a hand game's page has no History section", async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await addByHand(request, { name: handGameName, bggRating: 7.5 });
		await collection.goto();
		const history = new HistoryPanel(page);

		await collection.openInfo(handGameName);

		await expect(collection.gamePage.fact('rating')).toContainText('7.5');
		await expect(history.section).toBeHidden();
	});

	test('S2 — the History section does not stay after a BGG game', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await collection.addGame({ name: handGameName });
		const history = new HistoryPanel(page);

		await collection.openInfo('Catan');
		await expect(history.section).toBeVisible();
		await collection.backToShelf();
		await collection.openInfo(handGameName);

		await expect(collection.gamePage.heading).toHaveText(handGameName);
		await expect(history.section).toBeHidden();
	});
});
