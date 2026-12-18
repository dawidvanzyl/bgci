import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { clearedText, failedWord, waitUntilRatingChip } from '../../fixtures/ownerRating';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — Cancel clear restores the BGG value', { tag: ['@75IT35'] }, () => {
	test('S1 — Cancel clear restores 7.0', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.failNextWrites(100);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await gamePage.openRatingSheet();
		await gamePage.clearRating();
		await waitUntilRatingChip(gamePage, failedWord, 20_000);

		await expect(gamePage.yoursCell('rating')).toHaveText(clearedText);
		await expect(gamePage.ratingChip).toHaveText(failedWord);
		await expect(gamePage.valuesFailed).toContainText(
			'Your rating was not cleared on BGG. Box Dragon tries again by itself.'
		);
		await expect(gamePage.valuesRetry).toHaveText('Retry now');
		await expect(gamePage.valuesCancel).toHaveText('Cancel clear');
		await expect(gamePage.valuesFailed.getByText('Cancel send')).toHaveCount(0);

		await gamePage.cancelSend();
		await gamePage.reload();

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
		await expect(gamePage.valuesFailed).toBeHidden();
		await expect(gamePage.valuesPending).toBeHidden();
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
	});
});
