import { expect, test } from '../../fixtures/base';
import { addCatanWithValues, boxOf, edgeTolerance } from '../../fixtures/bggValues';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('BGG table — the phone game page shows two rows of two', { tag: ['@75IT9'] }, () => {
	test('S1 — the phone table is two rows of two', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		for (const key of ['rating', 'weight', 'players', 'age'] as const) {
			await expect(gamePage.bggCell(key)).toBeVisible();
		}
		const rating = await boxOf(gamePage.bggCell('rating'));
		const weight = await boxOf(gamePage.bggCell('weight'));
		const players = await boxOf(gamePage.bggCell('players'));
		const age = await boxOf(gamePage.bggCell('age'));
		expect(Math.abs(rating.y - weight.y)).toBeLessThanOrEqual(edgeTolerance);
		expect(rating.x).toBeLessThan(weight.x);
		expect(Math.abs(players.y - age.y)).toBeLessThanOrEqual(edgeTolerance);
		expect(players.x).toBeLessThan(age.x);
		expect(players.y).toBeGreaterThan(rating.y + rating.height);
		expect(Math.abs(rating.x - players.x)).toBeLessThanOrEqual(edgeTolerance);
		await expect(gamePage.bggCell('rating')).toContainText('7.7');
		await expect(gamePage.bggCell('weight')).toContainText('2.32');
		await expect(gamePage.bggCell('players')).toContainText('Best with 4, 5');
		await expect(gamePage.bggCell('age')).toContainText('8 and up');
		await expect(gamePage.bggNote('players')).toHaveText('The box says 2–7');
		await expect(gamePage.bggNote('age')).toHaveText('The box says 10+');
	});
});
