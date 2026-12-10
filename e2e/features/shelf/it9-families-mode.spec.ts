import { expect, test } from '../../fixtures/base';
import { phoneViewport, seedHandFamilies, type HandFamilies } from '../../fixtures/shelfSeeds';
import { ShelfPage } from '../../pages/ShelfPage';

async function expectBothClosed(shelf: ShelfPage, games: HandFamilies): Promise<void> {
	for (const baseId of [games.harbourLights, games.lanternRoad]) {
		await expect(shelf.familyToggle(baseId)).toHaveText('Show');
		await expect(shelf.familyToggle(baseId)).toHaveAttribute('aria-expanded', 'false');
	}
}

async function expectBothFamiliesOpen(shelf: ShelfPage, games: HandFamilies): Promise<void> {
	const harbour = shelf.familyBand('Harbour Lights');
	await expect(harbour).toBeVisible();
	await expect(shelf.card(games.stormSeason, harbour)).toBeVisible();
	await expect(shelf.card(games.nightMarket, harbour)).toBeVisible();
	await expect(shelf.cardsIn(harbour)).toHaveCount(3);
	const lantern = shelf.familyBand('Lantern Road');
	await expect(lantern).toBeVisible();
	await expect(shelf.card(games.ferryCrossing, lantern)).toBeVisible();
	await expect(shelf.cardsIn(lantern)).toHaveCount(2);
}

test.describe('Shelf — Families mode opens every family', { tag: ['@162IT9'] }, () => {
	test('S1 — Families opens every family', async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expectBothClosed(shelf, games);

		await shelf.modeButton('families').click();

		await expect(shelf.modeButton('families')).toHaveAttribute('aria-pressed', 'true');
		await expectBothFamiliesOpen(shelf, games);
		await expect(shelf.card(games.quietMeadow)).toBeVisible();
		await expect(shelf.familyToggle(games.quietMeadow)).toHaveCount(0);
		await expect(shelf.count).toHaveText('3 base games · 3 expansions');
	});

	test('S2 — back to Base games closes them', async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.modeButton('families')).toBeVisible();
		await shelf.modeButton('families').click();
		await expectBothFamiliesOpen(shelf, games);

		await shelf.modeButton('base').click();

		await expectBothClosed(shelf, games);
		await expect(shelf.familyBand('Harbour Lights')).toHaveCount(0);
		await expect(shelf.familyBand('Lantern Road')).toHaveCount(0);
	});

	test('S3 — phone: Open every family', async ({ page, request }) => {
		await page.setViewportSize(phoneViewport);
		const games = await seedHandFamilies(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.openFiltersButton).toBeVisible();

		await shelf.openFiltersButton.click();
		await shelf.filtersSheet.getByTestId('mode-families').click();
		await expect(shelf.filtersDoneButton).toHaveText(/^\s*Show \d+ games\s*$/);
		await shelf.filtersDoneButton.click();

		await expect(shelf.filtersSheet).toBeHidden();
		for (const id of [games.stormSeason, games.nightMarket, games.ferryCrossing]) {
			await expect(shelf.card(id)).toBeVisible();
		}
		await expect(shelf.familyToggle(games.harbourLights)).toHaveAttribute('aria-expanded', 'true');
		await expect(shelf.familyToggle(games.lanternRoad)).toHaveAttribute('aria-expanded', 'true');
	});

	test('S4 — mode, view, sort and filters survive a reload, and the search text does not', async ({
		page,
		request,
	}) => {
		const values = { bggWeight: 2.0, minPlayers: 1, maxPlayers: 4 };
		const games = await seedHandFamilies(request, { quietMeadow: values, ferryCrossing: values });
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.modeButton('families')).toBeVisible();
		await shelf.modeButton('families').click();
		await shelf.listButton.click();
		await shelf.sortSelect.selectOption({ label: 'Recently added' });
		await shelf.levelButton('journeyman').click();
		await shelf.playersSelect.selectOption({ label: '2 players' });
		await shelf.search.fill('o');
		await expect(shelf.count).toHaveText('2 base games · 1 expansion match');

		await shelf.reload();

		await expect(shelf.modeButton('families')).toHaveAttribute('aria-pressed', 'true');
		await expect(shelf.listButton).toHaveAttribute('aria-pressed', 'true');
		await expect(shelf.sortSelect.locator('option:checked')).toHaveText('Recently added');
		await expect(shelf.levelButton('journeyman')).toHaveAttribute('aria-pressed', 'true');
		await expect(shelf.playersSelect.locator('option:checked')).toHaveText('2 players');
		await expect(shelf.search).toHaveValue('');
		await expect(shelf.card(games.quietMeadow)).toBeVisible();
		const lantern = shelf.familyBand('Lantern Road');
		await expect(lantern).toBeVisible();
		await expect(shelf.card(games.ferryCrossing, lantern)).toBeVisible();
		await expect(shelf.card(games.harbourLights)).toHaveCount(0);
		await expect(shelf.count).toHaveText('2 base games · 1 expansion match');
	});
});
