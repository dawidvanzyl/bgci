import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { failedWord, ratingOutcomes, saveRatingEight, waitUntilRatingChip } from '../../fixtures/ownerRating';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — the slow retry sends a failed rating', { tag: ['@75IT31'] }, () => {
	test('S1 — the slow retry sends it', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(120_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.failNextWrites(3);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await saveRatingEight(gamePage);
		await waitUntilRatingChip(gamePage, failedWord, 20_000);
		await expect(gamePage.ratingChip).toHaveText(failedWord);

		await waitUntilRatingChip(gamePage, null, 60_000);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toBeHidden();
		await expect(gamePage.valuesFailed).toBeHidden();
		const writes = await mockBgg.ratingWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(Number(writes[0].rating)).toBe(8);
		expect(await ratingOutcomes(mockBgg)).toHaveLength(4);
	});
});
