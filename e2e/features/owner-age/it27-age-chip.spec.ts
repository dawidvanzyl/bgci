import { expect, test } from '../../fixtures/base';
import { boxOf } from '../../fixtures/bggValues';
import { catanBggId } from '../../fixtures/bggSeeds';
import { ageText, waitUntilAgeSent } from '../../fixtures/ownerAge';
import { pendingWord } from '../../fixtures/ownerRating';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

async function saveTen(gamePage: GamePage, id: string): Promise<void> {
	await gamePage.goto(id);
	await gamePage.openAgeSheet();
	await gamePage.pickAge(10);
	await gamePage.saveAge();
}

test.describe('Age vote — the chip shows while the send waits', { tag: ['@75IT27'] }, () => {
	test('S1 — Pending first, then no chip', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { minAge: 8 });
		await mockBgg.holdWrites('all');
		const gamePage = new GamePage(page);

		await saveTen(gamePage, id);

		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
		await expect(gamePage.ageChip).toHaveText(pendingWord);

		await mockBgg.releaseWrites();
		await waitUntilAgeSent(gamePage, jobsDashboard);

		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
		await expect(gamePage.ageChip).toBeHidden();
		expect((await mockBgg.ownerValues(catanBggId)).minAge).toBe(10);
		expect(await mockBgg.ageWrites(catanBggId)).toHaveLength(1);
	});

	test('S2 — negative: a vote that BGG answers with 200 and no poll never loses its chip', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { minAge: 8 });
		await mockBgg.setSignedOutVotePosts(true);
		const gamePage = new GamePage(page);

		await saveTen(gamePage, id);
		await expect
			.poll(
				async () =>
					(await mockBgg.attempts('age', (attempt) => attempt.bggId === catanBggId && attempt.outcome === 'rejected'))
						.length,
				{
					message: 'Mock BGG records two rejected age votes: the vote, and the repeat after a new login',
					timeout: 60_000,
				}
			)
			.toBeGreaterThanOrEqual(2);
		await gamePage.reload();

		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
		await expect(gamePage.ageChip).toHaveText(/^(Pending|Failed)$/);
		expect(await mockBgg.ageWrites(catanBggId)).toHaveLength(0);
		expect((await mockBgg.ownerValues(catanBggId)).minAge).toBe(8);
	});

	test('S3 — phone: the chip shows on the phone layout', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { minAge: 8 });
		await mockBgg.holdWrites('all');
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await saveTen(gamePage, id);

		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
		await expect(gamePage.ageChip).toHaveText(pendingWord);
		const value = await boxOf(gamePage.yoursCell('age'));
		const chip = await boxOf(gamePage.ageChip);
		expect(chip.y).toBeGreaterThan(value.y);
	});
});
