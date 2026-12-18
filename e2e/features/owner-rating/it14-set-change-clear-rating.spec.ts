import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { addYoursText, ownerRatingAfterWrites, waitUntilRatingSent } from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — the owner sets a rating with no typing', { tag: ['@75IT14'] }, () => {
	test('S1 — desktop: 8 and the half give 8.5', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await gamePage.pickWhole(8);
		await gamePage.toggleHalf();
		await expect(gamePage.ratingValue).toHaveText('8.5');
		await gamePage.saveRating();

		await expect(gamePage.yoursCell('rating')).toHaveText('8.5');
		await waitUntilRatingSent(gamePage, jobsDashboard);
		await expect(gamePage.yoursCell('rating')).toHaveText('8.5');
		await expect(gamePage.ratingChip).toBeHidden();
		expect(await mockBgg.ratingWrites(catanBggId)).toHaveLength(1);
		expect(await ownerRatingAfterWrites(mockBgg, catanBggId)).toBe(8.5);
	});

	test('S2 — phone: the same pick in the bottom sheet', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await expect(gamePage.ratingSheet.getByRole('heading', { name: 'Your rating' })).toBeVisible();
		await expect(gamePage.ratingSave).toBeVisible();
		await expect(gamePage.ratingClear).toBeHidden();
		await gamePage.pickWhole(8);
		await gamePage.toggleHalf();
		await expect(gamePage.ratingValue).toHaveText('8.5');
		await gamePage.saveRating();

		await expect(gamePage.yoursCell('rating')).toHaveText('8.5');
	});

	test('S3 — negative: Cancel changes nothing', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await gamePage.pickWhole(8);
		await gamePage.toggleHalf();
		await gamePage.cancelRating();

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
		await gamePage.reload();
		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
		expect(await mockBgg.attempts('rating')).toEqual([]);
		expect(await jobsDashboard.jobCountInAnyState('BGG rating')).toBe(0);
	});

	test('S4 — negative: Save is not allowed with no whole number', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.ratingAdd.click();
		await gamePage.ratingSheet.waitFor();
		await gamePage.toggleHalf();

		await expect(gamePage.ratingSave).toBeDisabled();
		await expect(gamePage.ratingSheet).toBeVisible();
		expect(await mockBgg.attempts('rating')).toEqual([]);
		await expect(gamePage.yoursCell('rating')).toHaveText(addYoursText);
	});
});
