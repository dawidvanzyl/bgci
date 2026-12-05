import { expect, test } from '../../fixtures/base';
import { handGameName, seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';
import { HistoryPanel } from '../../pages/HistoryPanel';

test.describe('Metric history — a game added by hand has no History tab', { tag: ['@74IT9'] }, () => {
	test("S1 — a hand game's dialog shows only Info and Expansions", async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: handGameName, rating: '7.5' });
		const history = new HistoryPanel(page);

		await collection.openEdit(handGameName);

		await expect(history.tabs).toHaveText(['Info', 'Expansions']);
		await expect(history.historyTab).toBeHidden();
	});

	test('S2 — the History tab does not stay after a BGG game', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await collection.addGame({ name: handGameName });
		const history = new HistoryPanel(page);

		await collection.openInfo('Catan');
		await expect(history.tabs).toHaveText(['Info', 'Expansions', 'History']);
		await history.open();
		await collection.closeModal();
		await collection.openEdit(handGameName);

		await expect(history.tabs).toHaveText(['Info', 'Expansions']);
		await expect(history.historyTab).toBeHidden();
		await expect(history.infoTab).toHaveClass(/\bactive\b/);
		await expect(collection.formField('name')).toHaveValue(handGameName);
		await expect(history.panel).toBeHidden();
	});
});
