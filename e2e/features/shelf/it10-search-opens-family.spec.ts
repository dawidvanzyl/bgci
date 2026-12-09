import { expect, test } from '../../fixtures/base';
import { phoneViewport, seedHandFamilies, type HandFamilies } from '../../fixtures/shelfSeeds';
import { ShelfPage } from '../../pages/ShelfPage';

const dimmed = /(?:^|\s)dim(?:\s|$)/;

async function expectOnlyStormSeasonUndimmed(shelf: ShelfPage, games: HandFamilies): Promise<void> {
	await expect(shelf.card(games.stormSeason)).toBeVisible();
	await expect(shelf.card(games.stormSeason)).not.toHaveClass(dimmed);
	await expect(shelf.card(games.nightMarket)).toBeVisible();
	await expect(shelf.card(games.nightMarket)).toHaveClass(dimmed);
}

async function expectThreeBaseGames(shelf: ShelfPage, games: HandFamilies): Promise<void> {
	for (const id of [games.harbourLights, games.lanternRoad, games.quietMeadow]) {
		await expect(shelf.card(id)).toBeVisible();
	}
}

test.describe('Shelf — a search that matches an expansion opens its family', { tag: ['@162IT10'] }, () => {
	test('S1 — the family opens by itself with the match', async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.search).toBeVisible();

		await shelf.search.fill('storm');

		await expect(shelf.familyBand('Harbour Lights')).toBeVisible();
		await expectOnlyStormSeasonUndimmed(shelf, games);
		await expect(shelf.card(games.lanternRoad)).toHaveCount(0);
		await expect(shelf.card(games.quietMeadow)).toHaveCount(0);
		await expect(shelf.count).toHaveText('1 base game · 1 expansion match');
	});

	test('S2 — clearing the search closes the family again', async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.search).toBeVisible();
		await shelf.search.fill('storm');
		await expect(shelf.familyBand('Harbour Lights')).toBeVisible();

		await shelf.search.fill('');

		await expect(shelf.familyBand('Harbour Lights')).toHaveCount(0);
		await expectThreeBaseGames(shelf, games);
		await expect(shelf.count).toHaveText('3 base games · 3 expansions');
	});

	test('S3 — a search that matches nothing', async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.search).toBeVisible();

		await shelf.search.fill('zzqx');

		await expect(shelf.noMatchState).toContainText('Nothing on the shelf matches');
		await expect(shelf.clearFiltersButton).toHaveText('Clear filters');

		await shelf.clearFiltersButton.click();

		await expect(shelf.search).toHaveValue('');
		await expectThreeBaseGames(shelf, games);
	});

	test('S4 — phone: the tree opens by itself', async ({ page, request }) => {
		await page.setViewportSize(phoneViewport);
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.search).toBeVisible();

		await shelf.search.fill('storm');

		await expect(shelf.card(games.harbourLights)).toBeVisible();
		await expectOnlyStormSeasonUndimmed(shelf, games);
		await expect(shelf.count).toHaveText('1 game · 1 expansion match');
	});
});
