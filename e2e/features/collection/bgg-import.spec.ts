import { expect, test } from '../../fixtures/base';
import { storedGame } from '../../fixtures/storedGames';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Add game — user adds a game from a BGG search result', { tag: ['@61IT5'] }, () => {
	test('S1 — BGG details survive a reload', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();

		await collection.importFromBgg('catan', 'Catan');
		await expect(collection.gamePage.heading).toHaveText('Catan');
		await collection.reload();
		await collection.backToShelf();

		const card = collection.card('Catan');
		await expect(card).toContainText('1995');
		await expect(collection.ratingBadge('Catan')).toHaveText(/7\.1/);
		await expect(card).toContainText('3–4 pl');
		await expect(card).toContainText('90 min');

		const stored = await storedGame(request, 'Catan');
		expect(stored).toMatchObject({
			categories: ['Negotiation'],
			mechanics: ['Dice Rolling', 'Trading'],
			designers: ['Klaus Teuber'],
			artists: ['Michael Menzel'],
			publishers: ['KOSMOS'],
			subdomains: ['Family Games'],
		});
		await collection.openInfo('Catan');
		await expect(collection.gamePage.editButton).toHaveCount(0);
		await expect(collection.gamePage.viewOnBggLink).toHaveAttribute('href', 'https://boardgamegeek.com/boardgame/13');
	});

	test('S2 — a BGG game and a manual game keep their source after reload', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.importFromBgg('catan', 'Catan');
		await collection.backToShelf();
		await expect(collection.card('Catan')).toBeVisible();
		await collection.addGame({ name: 'Homebrew Game' });

		await collection.reload();

		await collection.openInfo('Catan');
		await expect(collection.gamePage.editButton).toHaveCount(0);
		await expect(collection.gamePage.viewOnBggLink).toHaveAttribute('href', 'https://boardgamegeek.com/boardgame/13');
		await collection.backToShelf();
		await collection.openInfo('Homebrew Game');
		await expect(collection.gamePage.editButton).toBeEnabled();
		await expect(collection.gamePage.viewOnBggLink).toHaveCount(0);
	});
});
