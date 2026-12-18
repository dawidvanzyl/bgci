import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { failRatingUntilFailed, failedWord, pendingWord, waitUntilRatingChip } from '../../fixtures/ownerRating';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — Retry now sends a failed rating at once', { tag: ['@75IT32'] }, () => {
	test('S1 — Retry now from the page callout', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await failRatingUntilFailed(gamePage, mockBgg);
		await mockBgg.failNextWrites(0);
		await mockBgg.holdWrites('next');

		await gamePage.retryNow();
		await expect
			.poll(async () => (await mockBgg.attempts('rating', (attempt) => attempt.outcome === null)).length, {
				message: 'The retried rating send reaches mock BGG',
			})
			.toBe(1);
		await gamePage.reload();

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		await expect(gamePage.valuesFailed).toBeHidden();

		await mockBgg.releaseWrites();
		await waitUntilRatingChip(gamePage, null, 15_000);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		const writes = await mockBgg.ratingWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(Number(writes[0].rating)).toBe(8);
	});

	test('S2 — negative: Retry now while BGG still rejects returns to Failed', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await failRatingUntilFailed(gamePage, mockBgg);
		await mockBgg.holdWrites('next');

		await gamePage.retryNow();
		await expect
			.poll(async () => (await mockBgg.attempts('rating', (attempt) => attempt.outcome === null)).length, {
				message: 'The retried rating send reaches mock BGG',
			})
			.toBe(1);
		await gamePage.reload();

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(pendingWord);

		await mockBgg.releaseWrites();
		await waitUntilRatingChip(gamePage, failedWord, 15_000);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
	});
});
