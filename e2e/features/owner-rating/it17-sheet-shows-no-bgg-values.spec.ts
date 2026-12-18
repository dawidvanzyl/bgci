import { expect, test } from '../../fixtures/base';
import { fullBggValues } from '../../fixtures/bggValues';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

const bggTexts = ['7.7', '108k', '2.32', 'Journeyman', 'The box says', 'Best with', 'and up', 'BGG'];

test.describe('Rating — the sheet shows no BGG values', { tag: ['@75IT17'] }, () => {
	test('S1 — desktop: the sheet has none of the BGG table values', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		await mockBgg.setGameMetrics(catanBggId, fullBggValues);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 6 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.bggCell('rating')).toContainText('7.7');

		await gamePage.openRatingSheet();

		for (const text of bggTexts) {
			await expect(gamePage.ratingSheet).not.toContainText(text);
		}
		await expect(gamePage.ratingValue).toHaveText('6.0');
	});

	test('S2 — phone: the same', async ({ page, request, mockBgg, jobsDashboard }) => {
		await mockBgg.setGameMetrics(catanBggId, fullBggValues);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 6 });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.bggCell('rating')).toContainText('7.7');

		await gamePage.openRatingSheet();

		for (const text of bggTexts) {
			await expect(gamePage.ratingSheet).not.toContainText(text);
		}
		await expect(gamePage.ratingValue).toHaveText('6.0');
	});
});
