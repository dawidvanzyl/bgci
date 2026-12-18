import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { ratingOutcomes, saveRatingEight, waitUntilRatingChip } from '../../fixtures/ownerRating';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — a rejected send is retried by itself', { tag: ['@75IT29'] }, () => {
	test('S1 — two rejections, then sent with no owner action', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.failNextWrites(2);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await saveRatingEight(gamePage);
		await waitUntilRatingChip(gamePage, null, 30_000);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toBeHidden();
		await expect(gamePage.valuesFailed).toBeHidden();
		const outcomes = await ratingOutcomes(mockBgg);
		expect(outcomes).toHaveLength(3);
		expect(outcomes.slice(0, 2)).not.toContain('accepted');
		expect(outcomes[2]).toBe('accepted');
		const writes = await mockBgg.ratingWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(Number(writes[0].rating)).toBe(8);
		await gamePage.reload();
		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toBeHidden();
	});
});
