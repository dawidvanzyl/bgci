import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { ownerRatingAfterWrites, waitUntilRatingSent } from '../../fixtures/ownerRating';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { GamePage } from '../../pages/GamePage';

async function rateEightAndSend(gamePage: GamePage, jobsDashboard: JobsDashboardPage, id: string): Promise<void> {
	await gamePage.goto(id);
	await gamePage.openRatingSheet();
	await gamePage.pickWhole(8);
	await gamePage.saveRating();
	await waitUntilRatingSent(gamePage, jobsDashboard);
}

async function requeueSentRating(jobsDashboard: JobsDashboardPage): Promise<void> {
	await jobsDashboard.openSucceeded();
	await jobsDashboard.openJob('BGG rating');
	await jobsDashboard.requeue();
	await jobsDashboard.waitUntilJobSucceededTimes(2);
}

test.describe('Rating — re-sending never creates a duplicate vote', { tag: ['@75IT45'] }, () => {
	test("S1 — a sent rating's job run again sends nothing", async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await rateEightAndSend(gamePage, jobsDashboard, id);

		await requeueSentRating(jobsDashboard);

		expect(await mockBgg.attempts('rating', (attempt) => attempt.bggId === catanBggId)).toHaveLength(1);
		expect(await mockBgg.ratingWrites(catanBggId)).toHaveLength(1);
		expect(await ownerRatingAfterWrites(mockBgg, catanBggId)).toBe(8);
		await gamePage.reload();
		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toBeHidden();
	});

	test('S2 — control: a new save of the same value is a new send', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await rateEightAndSend(gamePage, jobsDashboard, id);
		await requeueSentRating(jobsDashboard);

		await gamePage.reload();
		await gamePage.openRatingSheet();
		await gamePage.pickWhole(8);
		await gamePage.saveRating();

		await expect
			.poll(async () => (await mockBgg.ratingWrites(catanBggId)).length, {
				message: 'The second save reaches mock BGG as a second rating write',
				timeout: 30_000,
			})
			.toBe(2);
		await expect
			.poll(
				async () => {
					await gamePage.reload();
					return gamePage.ratingChip.count();
				},
				{ message: 'The rating chip is gone after the second send', timeout: 30_000 }
			)
			.toBe(0);
		expect(await ownerRatingAfterWrites(mockBgg, catanBggId)).toBe(8);
	});
});
