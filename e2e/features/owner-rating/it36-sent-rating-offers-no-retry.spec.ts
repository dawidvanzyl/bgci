import { expect, test } from '../../fixtures/base';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { failRatingUntilFailed, saveRatingEight, waitUntilRatingSent } from '../../fixtures/ownerRating';
import { GamePage } from '../../pages/GamePage';

async function expectNoSendControls(gamePage: GamePage): Promise<void> {
	await expect(gamePage.ratingSendPending).toBeHidden();
	await expect(gamePage.ratingSendFailed).toBeHidden();
	await expect(gamePage.ratingRetry).toBeHidden();
	await expect(gamePage.ratingCancelSend).toBeHidden();
}

test.describe('Rating — a sent rating offers no Retry now and no Cancel send', { tag: ['@75IT36'] }, () => {
	test('S1 — an imported rating', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();

		await expectNoSendControls(gamePage);
		await expect(gamePage.ratingSave).toBeVisible();
		await expect(gamePage.ratingClear).toBeVisible();
		await expect(gamePage.ratingCancel).toBeVisible();
	});

	test('S2 — a rating the owner saved and the jobs service sent', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await saveRatingEight(gamePage);
		await waitUntilRatingSent(gamePage, jobsDashboard);

		await gamePage.openRatingSheet();

		await expectNoSendControls(gamePage);
		await expect(gamePage.valuesFailed).toBeHidden();
		await expect(gamePage.valuesPending).toBeHidden();
	});

	test('S3 — contrast: the sheet of a failed rating offers both', async ({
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

		await gamePage.openRatingSheet();

		await expect(gamePage.ratingSendFailed).toContainText('Not sent. Box Dragon tries again by itself.');
		await expect(gamePage.ratingRetry).toHaveText('Retry now');
		await expect(gamePage.ratingCancelSend).toHaveText('Cancel send');
	});
});
