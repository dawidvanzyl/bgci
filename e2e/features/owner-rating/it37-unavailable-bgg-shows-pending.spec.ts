import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { failedWord, pendingWord, saveRatingEight } from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

async function reloadUntilPendingCallout(gamePage: GamePage): Promise<void> {
	await expect
		.poll(
			async () => {
				await gamePage.reload();
				return gamePage.valuesPending.count();
			},
			{ message: 'The pend callout shows', timeout: 15_000 }
		)
		.toBe(1);
}

test.describe('Rating — an unavailable BGG leaves the rating Pending', { tag: ['@75IT37'] }, () => {
	test('S1 — desktop', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(90_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.setAvailable(false);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await saveRatingEight(gamePage);
		await reloadUntilPendingCallout(gamePage);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		await expect(gamePage.valuesPending).toContainText(
			'1 change waits to be sent to BGG. BGG is unreachable, so it waits and retries. Nothing is lost.'
		);

		await page.waitForTimeout(10_000);
		await gamePage.reload();

		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		await expect(gamePage.ratingChip).not.toHaveText(failedWord);
		await expect(gamePage.valuesFailed).toBeHidden();
		expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
	});

	test('S2 — phone', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(60_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.setAvailable(false);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await saveRatingEight(gamePage);
		await reloadUntilPendingCallout(gamePage);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		await expect(gamePage.valuesPending).toContainText('1 change waits for BGG. Nothing is lost.');
	});
});
