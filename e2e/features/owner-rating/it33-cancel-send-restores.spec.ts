import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { failRatingUntilFailed } from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

const slowIntervalPassMs = 35_000;

test.describe('Rating — Cancel send restores the BGG value', { tag: ['@75IT33'] }, () => {
	test('S1 — desktop: Cancel send restores the BGG value', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(90_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await failRatingUntilFailed(gamePage, mockBgg);

		await gamePage.cancelSend();
		await gamePage.reload();

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
		await expect(gamePage.valuesFailed).toBeHidden();
		await expect(gamePage.valuesPending).toBeHidden();

		const attemptsAtCancel = (await mockBgg.attempts('rating')).length;
		await mockBgg.failNextWrites(0);
		await page.waitForTimeout(slowIntervalPassMs);
		await gamePage.reload();

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
		expect((await mockBgg.attempts('rating')).length).toBe(attemptsAtCancel);
	});

	test('S2 — phone: Cancel send on the phone callout', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await failRatingUntilFailed(gamePage, mockBgg);

		await gamePage.cancelSend();

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
	});
});
