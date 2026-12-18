import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { catanBggId, waitForBggStatus } from '../../fixtures/bggSeeds';
import { expectGameAddress } from '../../fixtures/gamePage';
import { addByHand, addFromBggByApi, phoneViewport, seedHandFamilies } from '../../fixtures/shelfSeeds';
import { journeymanLevel } from '../../fixtures/weightLevels';
import { GamePage } from '../../pages/GamePage';
import { ShelfPage } from '../../pages/ShelfPage';

const name = 'Harbour Lights';

/** The page of the game is open, with its name as the heading, and the Shelf tab stays active. */
async function expectPageOf(page: Page, id: string, heading: string): Promise<void> {
	const gamePage = new GamePage(page);
	await expectGameAddress(page, id);
	await expect(gamePage.heading).toHaveText(heading);
	await expect(new ShelfPage(page).shelfTab).toHaveAttribute('aria-current', 'page');
}

test.describe('Game page — a card on the Shelf opens the page of its game', { tag: ['@162IT1'] }, () => {
	test("S1 — a card in Covers opens the game's page", async ({ page, request }) => {
		const id = await addByHand(request, { name });
		const shelf = new ShelfPage(page);
		await shelf.goto();

		await shelf.cardLink(id).click();

		await expectPageOf(page, id, name);
		await expect(new GamePage(page).backLink).toBeVisible();
		await expect(new GamePage(page).credits).toHaveCount(0);
	});

	test("S2 — a row in List opens the game's page", async ({ page, request }) => {
		const id = await addByHand(request, { name });
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await shelf.listButton.click();

		await shelf.cardLink(id).click();

		await expectPageOf(page, id, name);
		await expect(new GamePage(page).backLink).toBeVisible();
	});

	test("S3 — a BGG base game's page shows its hero", async ({ page, request }) => {
		const id = await addFromBggByApi(request, catanBggId);
		await waitForBggStatus(request, 'Catan', 'sent');
		const shelf = new ShelfPage(page);
		await shelf.goto();

		await shelf.cardLink(id).click();

		await expectPageOf(page, id, 'Catan');
		const gamePage = new GamePage(page);
		await expect(gamePage.root.getByText(/\b1995\b/)).toBeVisible();
		await expect(gamePage.status).toHaveText('Sent');
		await expect(gamePage.credit('designers')).toHaveText('DesignerKlaus Teuber');
		await expect(gamePage.credit('artists')).toHaveText('ArtistMichael Menzel');
		await expect(gamePage.credit('publishers')).toHaveText('PublisherKOSMOS');
		await expect(gamePage.bggCell('rating')).toContainText('7.1');
		await expect(gamePage.bggCell('rating')).toContainText('52.9k ratings');
		await expect(gamePage.bggCell('weight')).toContainText('2.30');
		await expect(gamePage.bggCell('weight')).toContainText('Journeyman');
		await expect(gamePage.bggCell('weight')).toHaveAttribute('title', `BGG weight 2.30 / 5 · ${journeymanLevel}`);
		await expect(gamePage.bggNote('players')).toHaveText('The box says 3–4');
		await expect(gamePage.freshness).toHaveText(/^\s*Read from BGG/);
		await expect(gamePage.editButton).toHaveCount(0);
		await expect(gamePage.viewOnBggLink).toHaveText('View on BGG');
		await expect(gamePage.viewOnBggLink).toHaveAttribute('target', '_blank');
	});

	test("S4 — the expansion group heading opens the base game's page", async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await shelf.modeButton('expansions').click();

		await shelf.expansionGroupLink(games.harbourLights).click();

		await expectPageOf(page, games.harbourLights, name);
	});

	test("S5 — phone: a list row opens the game's page", async ({ page, request }) => {
		await page.setViewportSize(phoneViewport);
		const id = await addByHand(request, { name });
		const shelf = new ShelfPage(page);
		await shelf.goto();

		await shelf.cardLink(id).click();

		await expectPageOf(page, id, name);
		const gamePage = new GamePage(page);
		await expect(gamePage.backLink).toContainText('Shelf');
		await expect(gamePage.actionsButton).toHaveAccessibleName('Edit or remove');
	});
});
