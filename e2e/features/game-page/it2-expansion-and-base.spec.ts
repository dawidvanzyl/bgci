import { expect, test } from '../../fixtures/base';
import { expectGameAddress } from '../../fixtures/gamePage';
import { phoneViewport, seedHandFamilies } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';
import { ShelfPage } from '../../pages/ShelfPage';

const base = 'Harbour Lights';
const stormSeason = 'Harbour Lights: Storm Season';
const nightMarket = 'Harbour Lights: Night Market';

test.describe('Game page — an expansion page links to its base game', { tag: ['@162IT2'] }, () => {
	test('S1 — from the family band to the expansion and back to the base game', async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		const gamePage = new GamePage(page);
		await shelf.goto();
		await shelf.familyToggle(games.harbourLights).click();

		await shelf.cardLink(games.stormSeason, shelf.familyBand(base)).click();

		await expectGameAddress(page, games.stormSeason);
		await expect(gamePage.heading).toHaveText(stormSeason);
		await expect(gamePage.parentLink).toHaveAccessibleName(`Expansion of ${base}`);
		await expect(shelf.shelfTab).toHaveAttribute('aria-current', 'page');

		await gamePage.parentLink.click();

		await expectGameAddress(page, games.harbourLights);
		await expect(gamePage.heading).toHaveText(base);
		await expect(shelf.shelfTab).toHaveAttribute('aria-current', 'page');
	});

	test("S2 — an expansion card in the Expansions mode opens the expansion's page", async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		const gamePage = new GamePage(page);
		await shelf.goto();
		await shelf.modeButton('expansions').click();

		await shelf.cardLink(games.nightMarket).click();

		await expectGameAddress(page, games.nightMarket);
		await expect(gamePage.heading).toHaveText(nightMarket);
		await expect(gamePage.parentLink).toHaveAccessibleName(`Expansion of ${base}`);
	});

	test('S3 — phone: inline family row to the expansion, then to the base game', async ({ page, request }) => {
		await page.setViewportSize(phoneViewport);
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		const gamePage = new GamePage(page);
		await shelf.goto();
		await shelf.familyToggle(games.harbourLights).click();

		await shelf.cardLink(games.stormSeason).click();

		await expect(gamePage.heading).toHaveText(stormSeason);
		await expect(gamePage.parentLink).toHaveAccessibleName(`Expansion of ${base} ›`);

		await gamePage.parentLink.click();

		await expect(gamePage.heading).toHaveText(base);
		await expect(gamePage.baseLine).toHaveText('Base game · 2 expansions');
		await expect(gamePage.ownedSection).toContainText('On your shelf · 2');
		await expect(gamePage.ownedRow(games.stormSeason)).toBeVisible();
		await expect(gamePage.ownedRow(games.nightMarket)).toBeVisible();
	});
});
