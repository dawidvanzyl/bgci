import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { saveRatingEight } from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — the sheet of a pending rating offers Cancel send', { tag: ['@75IT34'] }, () => {
	test('S1 — desktop: pend callout in the sheet, Cancel send', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.setAvailable(false);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await saveRatingEight(gamePage);

		await gamePage.openRatingSheet();

		await expect(gamePage.ratingSendPending).toContainText('Not sent yet. It waits and retries.');
		await expect(gamePage.ratingCancelSend).toHaveText('Cancel send');
		await expect(gamePage.ratingSendPending.getByRole('button')).toHaveCount(1);
		await expect(gamePage.ratingRetry).toBeHidden();

		await gamePage.cancelSendInSheet();

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
		await mockBgg.setAvailable(true);
		await page.waitForTimeout(5_000);
		await gamePage.reload();
		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
	});

	test('S2 — phone: the short pend wording', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.setAvailable(false);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await saveRatingEight(gamePage);

		await gamePage.openRatingSheet();

		await expect(gamePage.ratingSendPending).toContainText('Not sent yet. It retries.');
		await expect(gamePage.ratingCancelSend).toHaveText('Cancel send');

		await gamePage.cancelSendInSheet();

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.ratingChip).toBeHidden();
	});
});
