import type { APIRequestContext } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { expectGameAddress } from '../../fixtures/gamePage';
import { addByHand, phoneViewport, seedHandFamilies } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';
import { ShelfPage } from '../../pages/ShelfPage';

const name = 'Lantern Road';

/** Two games, so the page must pick the right one. Returns the id of Lantern Road. */
async function seedTwoGames(request: APIRequestContext): Promise<string> {
	const id = await addByHand(request, { name, minPlayers: 2, maxPlayers: 5 });
	await addByHand(request, { name: 'Quiet Meadow' });
	return id;
}

test.describe('Game page — its address shows the game', { tag: ['@162IT3'] }, () => {
	test('S1 — a direct load of the address shows the game', async ({ page, request }) => {
		const id = await seedTwoGames(request);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText(name);
		await expect(gamePage.fact('players')).toContainText('2–5');
		await expect(gamePage.status).toHaveText('By hand');
		await expect(gamePage.freshness).toHaveText('Added by hand. No BGG values.');
		await expect(new ShelfPage(page).shelfTab).toHaveAttribute('aria-current', 'page');
	});

	test('S2 — a reload on the page keeps the game', async ({ page, request }) => {
		const id = await seedTwoGames(request);
		const shelf = new ShelfPage(page);
		const gamePage = new GamePage(page);
		await shelf.goto();
		await shelf.cardLink(id).click();
		await expectGameAddress(page, id);

		await gamePage.reload();

		await expectGameAddress(page, id);
		await expect(gamePage.heading).toHaveText(name);
	});

	test("S3 — phone: a direct load of an expansion's address", async ({ page, request }) => {
		await page.setViewportSize(phoneViewport);
		const games = await seedHandFamilies(request);
		const gamePage = new GamePage(page);
		const expansion = 'Lantern Road: Ferry Crossing';

		await gamePage.goto(games.ferryCrossing);

		await expect(gamePage.heading).toHaveText(expansion);
		await expect(gamePage.parentLink).toHaveAccessibleName(`Expansion of ${name} ›`);
		// The title of the back bar and the heading of the header.
		await expect(gamePage.root.getByText(expansion, { exact: true }).filter({ visible: true })).toHaveCount(2);
	});
});
