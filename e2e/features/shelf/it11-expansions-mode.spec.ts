import { expect, test } from '../../fixtures/base';
import { addByHand, phoneViewport, seedFamiliesWithOrphan } from '../../fixtures/shelfSeeds';
import { ShelfPage } from '../../pages/ShelfPage';

type Games = Awaited<ReturnType<typeof seedFamiliesWithOrphan>>;

/** The three groups in their order, each with its heading, its count and its cards in name order. */
async function expectThreeGroups(shelf: ShelfPage, games: Games): Promise<void> {
	await expect(shelf.expansionGroups).toHaveCount(3);
	const bases = [
		{ id: games.harbourLights, name: 'Harbour Lights', count: '2 of 2', cards: [games.nightMarket, games.stormSeason] },
		{ id: games.lanternRoad, name: 'Lantern Road', count: '1 of 1', cards: [games.ferryCrossing] },
	];
	for (const [position, { id, name, count, cards }] of bases.entries()) {
		await expect(shelf.expansionGroups.nth(position)).toHaveAttribute('data-testid', `xgroup-${id}`);
		await expect(shelf.expansionGroupLink(id)).toHaveRole('link');
		await expect(shelf.expansionGroupLink(id)).toHaveText(name);
		await expect(shelf.expansionGroupCount(id)).toHaveText(count);
		const listed = shelf.cardsIn(shelf.expansionGroup(id));
		await expect(listed).toHaveCount(cards.length);
		for (const [index, cardId] of cards.entries()) {
			await expect(listed.nth(index)).toHaveAttribute('data-testid', `game-card-${cardId}`);
		}
	}
	await expect(shelf.expansionGroups.nth(2)).toHaveAttribute('data-testid', 'xgroup-orphans');
	await expect(shelf.orphanGroup).toContainText('Base game not on your shelf');
	await expect(shelf.cardsIn(shelf.orphanGroup)).toHaveCount(1);
	await expect(shelf.card(games.tinMines, shelf.orphanGroup)).toContainText('Copper Coast: Tin Mines');
}

test.describe('Shelf — Expansions mode groups the expansions by base game', { tag: ['@162IT11'] }, () => {
	test('S1 — groups, counts and the last group', async ({ page, request }) => {
		const games = await seedFamiliesWithOrphan(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.modeButton('expansions')).toBeVisible();

		await shelf.modeButton('expansions').click();

		await expectThreeGroups(shelf, games);
		await expect(shelf.card(games.stormSeason).getByText('Storm Season', { exact: true })).toBeVisible();
		await expect(shelf.count).toHaveText('4 of 4 expansions');
	});

	test('S2 — a filter changes the shown count and leaves out empty groups', async ({ page, request }) => {
		const games = await seedFamiliesWithOrphan(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.modeButton('expansions')).toBeVisible();
		await shelf.modeButton('expansions').click();

		await shelf.search.fill('storm');

		await expect(shelf.expansionGroups).toHaveCount(1);
		await expect(shelf.expansionGroupLink(games.harbourLights)).toHaveText('Harbour Lights');
		await expect(shelf.expansionGroupCount(games.harbourLights)).toHaveText('1 of 2');
		await expect(shelf.card(games.stormSeason, shelf.expansionGroup(games.harbourLights))).toBeVisible();
		await expect(shelf.count).toHaveText('1 of 4 expansions');
	});

	test('S3 — no expansion matches', async ({ page, request }) => {
		await seedFamiliesWithOrphan(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.modeButton('expansions')).toBeVisible();
		await shelf.modeButton('expansions').click();

		await shelf.search.fill('zzqx');

		await expect(page.getByRole('heading', { name: 'No expansion matches' })).toBeVisible();
		await expect(shelf.clearFiltersButton).toHaveText('Clear filters');
	});

	test('S4 — no expansions at all', async ({ page, request }) => {
		await addByHand(request, { name: 'Quiet Meadow' });
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.modeButton('expansions')).toBeVisible();

		await shelf.modeButton('expansions').click();

		await expect(page.getByRole('heading', { name: 'No expansions on your shelf' })).toBeVisible();
		await expect(page.getByText('Search BGG on Find to add one. It joins its base game on your shelf.')).toBeVisible();
	});

	test('S5 — phone: the Expansions tab groups the expansions', async ({ page, request }) => {
		await page.setViewportSize(phoneViewport);
		const games = await seedFamiliesWithOrphan(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.modeButton('expansions')).toBeVisible();

		await shelf.modeButton('expansions').click();

		await expect(shelf.modeButton('expansions')).toContainText('4');
		await expectThreeGroups(shelf, games);
		await expect(shelf.count).toHaveText('4 of 4 expansions');
	});

	test('S6 — Expansions mode survives a reload', async ({ page, request }) => {
		const games = await seedFamiliesWithOrphan(request);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.modeButton('expansions')).toBeVisible();
		await shelf.modeButton('expansions').click();

		await shelf.reload();

		await expect(shelf.modeButton('expansions')).toHaveAttribute('aria-pressed', 'true');
		await expectThreeGroups(shelf, games);
		await expect(shelf.count).toHaveText('4 of 4 expansions');
	});
});
