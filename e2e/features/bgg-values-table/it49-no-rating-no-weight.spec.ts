import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { addCatanWithValues, boxOf, edgeTolerance, fullBggValues } from '../../fixtures/bggValues';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

const noRatingNoWeight = { ...fullBggValues, rating: 0, weight: 0 };

async function expectOnlyPollCells(page: Page): Promise<void> {
	const gamePage = new GamePage(page);
	await expect(gamePage.heading).toHaveText('Catan');
	await expect(gamePage.bggTable.getByRole('heading', { name: 'BGG' })).toBeVisible();
	await expect(gamePage.bggHeadings).toHaveText(['Player count', 'Age']);
	await expect(gamePage.bggCell('rating')).toBeHidden();
	await expect(gamePage.bggCell('weight')).toBeHidden();
	await expect(gamePage.bggCell('players')).toContainText('Best with 4, 5');
	await expect(gamePage.bggNote('players')).toHaveText('The box says 2–7');
	await expect(gamePage.bggCell('age')).toContainText('8 and up');
	await expect(gamePage.bggNote('age')).toHaveText('The box says 10+');
	for (const cell of await gamePage.bggTable.getByRole('cell').all()) {
		await expect(cell).not.toHaveText(/^\s*$/);
		await expect(cell).not.toHaveText(/^\s*[-–—]\s*$/);
	}
	await expect(gamePage.root.getByTestId('game-load-error')).toBeHidden();
}

test.describe('BGG table — a game with no rating and no weight leaves those cells out', { tag: ['@75IT49'] }, () => {
	test('S1 — desktop: no rating and no weight', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg, noRatingNoWeight);

		await new GamePage(page).goto(id);

		await expectOnlyPollCells(page);
	});

	test('S2 — phone: no rating and no weight', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg, noRatingNoWeight);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expectOnlyPollCells(page);
		const players = await boxOf(gamePage.bggCell('players'));
		const age = await boxOf(gamePage.bggCell('age'));
		expect(Math.abs(players.y - age.y)).toBeLessThanOrEqual(edgeTolerance);
	});
});
