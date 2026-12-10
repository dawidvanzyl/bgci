import { expect, test } from '../../fixtures/base';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Add game — user adds a game from a BGG search result', { tag: ['@61IT5'] }, () => {
	test('S1 — BGG details survive a reload', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();

		await collection.importFromBgg('catan', 'Catan');
		await expect(collection.card('Catan')).toBeVisible();
		await collection.reload();

		const card = collection.card('Catan');
		await expect(card).toContainText('1995');
		await expect(collection.ratingBadge('Catan')).toHaveText(/7\.1/);
		await expect(card).toContainText('3–4 pl');
		await expect(card).toContainText('90 min');

		await collection.openInfo('Catan');
		const column = (header: string) =>
			collection.infoPanel.locator('.info-column', {
				has: page.locator('.info-column-header', { hasText: header }),
			});
		await expect(column('Categories').locator('.tag')).toHaveText(['Negotiation']);
		await expect(column('Mechanics').locator('.tag')).toHaveText(['Dice Rolling', 'Trading']);
		await expect(column('Credits').locator('.credits-name')).toHaveText(['Klaus Teuber', 'Michael Menzel', 'KOSMOS']);
		await expect(collection.infoPanel.locator('.tag-subdomain')).toHaveText(['Family Games']);
		await expect(collection.infoEditButton).toHaveCount(0);
		await expect(collection.infoBggLink).toHaveAttribute('href', /boardgame\/13$/);
	});

	test('S2 — a BGG game and a manual game keep their source after reload', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.importFromBgg('catan', 'Catan');
		await expect(collection.card('Catan')).toBeVisible();
		await collection.addGame({ name: 'Homebrew Game' });

		await collection.reload();

		await collection.openInfo('Catan');
		await expect(collection.infoBggLink).toBeVisible();
		await expect(collection.infoEditButton).toHaveCount(0);
		await collection.closeModal();
		await collection.openInfo('Homebrew Game');
		await expect(collection.infoEditButton).toBeVisible();
		await expect(collection.infoBggLink).toHaveCount(0);
	});
});
