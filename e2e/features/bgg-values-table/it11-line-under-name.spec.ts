import { expect, test } from '../../fixtures/base';
import { addCatanWithValues, fullBggValues } from '../../fixtures/bggValues';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('BGG table — the line under the name replaces the fact tiles', { tag: ['@75IT11'] }, () => {
	test('S1 — desktop: the line under the name and no fact tiles', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.line).toHaveText('2010 • 30 min');
		await expect(gamePage.factTiles).toHaveCount(0);
		await expect(gamePage.status).toBeVisible();
	});

	test('S2 — phone: the same line and no stat tiles', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.line).toHaveText('2010 • 30 min');
		await expect(gamePage.factTiles).toHaveCount(0);
	});

	test('S3 — a part with no value is left out with its separator', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg, {
			...fullBggValues,
			playTime: 0,
			minPlayTime: 0,
			maxPlayTime: 0,
		});
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.line).toHaveText('2010');
		await expect(gamePage.line).not.toContainText('•');
		await expect(gamePage.line).not.toContainText('min');
	});
});
