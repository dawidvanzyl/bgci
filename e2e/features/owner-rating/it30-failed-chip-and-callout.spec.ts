import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import {
	failRatingUntilFailed,
	failedWord,
	pendingWord,
	saveRatingEight,
} from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — a failed send shows a Failed chip and a callout', { tag: ['@75IT30'] }, () => {
	test('S1 — desktop: Failed chip and the fail callout', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await failRatingUntilFailed(gamePage, mockBgg);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(failedWord);
		await expect(gamePage.valuesFailed).toHaveCount(1);
		await expect(gamePage.valuesFailed).toContainText(
			'Your rating was not sent to BGG. Box Dragon tries again by itself.'
		);
		await expect(gamePage.valuesRetry).toHaveText('Retry now');
		await expect(gamePage.valuesCancel).toHaveText('Cancel send');
		await expect(gamePage.valuesFailed.getByRole('button')).toHaveCount(2);
		const outcomes = (await mockBgg.attempts('rating')).map((attempt) => attempt.outcome);
		expect(outcomes.length).toBeGreaterThanOrEqual(3);
		expect(outcomes).not.toContain('accepted');
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
		await gamePage.reload();
		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(failedWord);
		await expect(gamePage.valuesFailed).toBeVisible();
	});

	test('S2 — phone: the short wording', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await failRatingUntilFailed(gamePage, mockBgg);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(failedWord);
		await expect(gamePage.valuesFailed).toContainText('Rating not sent. Box Dragon retries.');
		await expect(gamePage.valuesRetry).toHaveText('Retry now');
		await expect(gamePage.valuesCancel).toHaveText('Cancel send');
	});

	test('S3 — negative: a pending send shows no fail callout and no Retry now', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.failNextWrites(1);
		await mockBgg.holdWrites('next');
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await saveRatingEight(gamePage);
		await expect
			.poll(async () => (await mockBgg.attempts('rating', (attempt) => attempt.outcome === null)).length, {
				message: 'The held rating send reaches mock BGG',
			})
			.toBe(1);
		await gamePage.reload();

		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		await expect(gamePage.valuesFailed).toBeHidden();
		await expect(gamePage.valuesRetry).toBeHidden();

		await mockBgg.releaseWrites();
		await expect
			.poll(
				async () => {
					await gamePage.reload();
					const chips = await gamePage.ratingChip.allTextContents();
					expect(chips.map((chip) => chip.trim())).not.toContain(failedWord);
					return chips.length;
				},
				{ message: 'The rating chip is gone', timeout: 20_000 }
			)
			.toBe(0);
		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		const writes = await mockBgg.ratingWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(Number(writes[0].rating)).toBe(8);
	});
});
