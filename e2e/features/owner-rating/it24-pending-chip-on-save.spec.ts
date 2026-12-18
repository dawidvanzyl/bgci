import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { holdRatingSend, pendingWord } from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — a saved rating shows a Pending chip', { tag: ['@75IT24'] }, () => {
	test('S1 — desktop: 8 saved while the send waits', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7, weightVote: 2 });
		await holdRatingSend(mockBgg);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();

		await gamePage.openRatingSheet();
		await gamePage.pickWhole(8);
		await gamePage.saveRating();

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		await expect(gamePage.ratingChip).toHaveCount(1);
		await gamePage.reload();
		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
	});

	test('S2 — phone: the chip on the phone table', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7, weightVote: 2 });
		await holdRatingSend(mockBgg);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();

		await gamePage.openRatingSheet();
		await gamePage.pickWhole(8);
		await gamePage.saveRating();

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		await expect(gamePage.ratingChip).toHaveCount(1);
		await gamePage.reload();
		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
	});
});
