import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { ownerWeightAfterWrites, waitUntilWeightSent } from '../../fixtures/ownerWeight';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { GamePage } from '../../pages/GamePage';

async function voteAdeptAndSend(gamePage: GamePage, jobsDashboard: JobsDashboardPage, id: string): Promise<void> {
	await gamePage.goto(id);
	await gamePage.openWeightSheet();
	await gamePage.pickLevel(3);
	await gamePage.saveWeight();
	await waitUntilWeightSent(gamePage, jobsDashboard);
}

async function requeueSentVote(jobsDashboard: JobsDashboardPage): Promise<void> {
	await jobsDashboard.openSucceeded();
	await jobsDashboard.openJob('BGG weight vote');
	await jobsDashboard.requeue();
	await jobsDashboard.waitUntilJobSucceededTimes(2);
}

test.describe('Weight vote — re-sending never creates a duplicate vote', { tag: ['@75IT46'] }, () => {
	test("S1 — a sent weight vote's job run again sends nothing", async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await voteAdeptAndSend(gamePage, jobsDashboard, id);

		await requeueSentVote(jobsDashboard);

		expect(await mockBgg.attempts('weight', (attempt) => attempt.bggId === catanBggId)).toHaveLength(1);
		expect(await mockBgg.weightWrites(catanBggId)).toHaveLength(1);
		expect(await ownerWeightAfterWrites(mockBgg, catanBggId)).toBe(3);
		await gamePage.reload();
		await expect(gamePage.yoursCell('weight')).toHaveText('3 · Adept');
		await expect(gamePage.weightChip).toBeHidden();
	});

	test('S2 — control: a new save of the same level is a new send', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await voteAdeptAndSend(gamePage, jobsDashboard, id);
		await requeueSentVote(jobsDashboard);

		await gamePage.reload();
		await gamePage.openWeightSheet();
		await gamePage.weightSave.click();
		await gamePage.weightSheet.waitFor({ state: 'hidden' });

		await expect
			.poll(async () => (await mockBgg.weightWrites(catanBggId)).length, {
				message: 'The second save reaches mock BGG as a second weight write',
				timeout: 30_000,
			})
			.toBe(2);
		await expect
			.poll(
				async () => {
					await gamePage.reload();
					return gamePage.weightChip.count();
				},
				{ message: 'The weight chip is gone after the second send', timeout: 30_000 }
			)
			.toBe(0);
		expect(await ownerWeightAfterWrites(mockBgg, catanBggId)).toBe(3);
	});
});
