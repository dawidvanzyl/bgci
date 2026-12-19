import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { ageText, waitUntilAgeSent } from '../../fixtures/ownerAge';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { GamePage } from '../../pages/GamePage';

async function requeueSentJob(jobsDashboard: JobsDashboardPage): Promise<void> {
	await jobsDashboard.openSucceeded();
	await jobsDashboard.openJob('BGG age vote');
	await jobsDashboard.requeue();
	await jobsDashboard.waitUntilJobSucceededTimes(2);
}

test.describe('Age vote — re-sending never creates a duplicate vote', { tag: ['@75IT47'] }, () => {
	test("S1 — a sent age vote's job run again sends nothing", async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { minAge: 8 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await gamePage.openAgeSheet();
		await gamePage.pickAge(10);
		await gamePage.saveAge();
		await waitUntilAgeSent(gamePage, jobsDashboard);

		await requeueSentJob(jobsDashboard);

		expect(await mockBgg.attempts('age', (attempt) => attempt.bggId === catanBggId)).toHaveLength(1);
		expect(await mockBgg.ageWrites(catanBggId)).toHaveLength(1);
		expect((await mockBgg.ownerValues(catanBggId)).minAge).toBe(10);
		await gamePage.reload();
		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
		await expect(gamePage.ageChip).toBeHidden();
	});

	test("S2 — a sent clear's job run again sends nothing and keeps the maximum age", async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, minAge: 10, maxAge: 14 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await gamePage.openAgeSheet();
		await gamePage.clearAgeVote();
		await waitUntilAgeSent(gamePage, jobsDashboard);

		await requeueSentJob(jobsDashboard);

		const writes = await mockBgg.ageWrites(catanBggId);
		expect(writes).toHaveLength(2);
		expect(writes[0].clear).toBe(true);
		expect(writes[1].maxAge).toBe(14);
		const owner = await mockBgg.ownerValues(catanBggId);
		expect(owner.minAge ?? null).toBeNull();
		expect(owner.maxAge).toBe(14);
	});
});
