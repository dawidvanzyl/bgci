import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { startJobs, stopJobs } from '../../fixtures/jobsRestart';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { failedWord, pendingWord, saveRatingEight, waitUntilRatingChip } from '../../fixtures/ownerRating';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — a save waits while the jobs service is stopped', { tag: ['@75IT39'] }, () => {
	test('S1 — the save waits for the jobs service', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(300_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		try {
			await stopJobs();

			await saveRatingEight(gamePage);
			await page.waitForTimeout(5_000);
			await gamePage.reload();

			await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
			await expect(gamePage.ratingChip).toHaveText(pendingWord);
			await expect(gamePage.ratingChip).not.toHaveText(failedWord);
			expect(await mockBgg.ratingWrites(catanBggId)).toEqual([]);
		} finally {
			await startJobs();
		}

		await waitUntilRatingChip(gamePage, null, 60_000);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		const writes = await mockBgg.ratingWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(Number(writes[0].rating)).toBe(8);
	});
});
