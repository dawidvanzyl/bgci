import { expect, test } from '../../fixtures/base';
import { boxOf } from '../../fixtures/bggValues';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { pendingWord } from '../../fixtures/ownerRating';
import { ownerWeightAfterWrites, waitUntilWeightSent } from '../../fixtures/ownerWeight';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

async function saveAdept(gamePage: GamePage, id: string): Promise<void> {
	await gamePage.goto(id);
	await gamePage.openWeightSheet();
	await gamePage.pickLevel(3);
	await gamePage.saveWeight();
}

test.describe('Weight vote — the chip shows while the send waits', { tag: ['@75IT26'] }, () => {
	test('S1 — Pending first, then no chip', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		await mockBgg.holdWrites('all');
		const gamePage = new GamePage(page);

		await saveAdept(gamePage, id);

		await expect(gamePage.yoursCell('weight')).toHaveText('3 · Adept');
		await expect(gamePage.weightChip).toHaveText(pendingWord);

		await mockBgg.releaseWrites();
		await waitUntilWeightSent(gamePage, jobsDashboard);

		await expect(gamePage.yoursCell('weight')).toHaveText('3 · Adept');
		await expect(gamePage.weightChip).toBeHidden();
		expect(await ownerWeightAfterWrites(mockBgg, catanBggId)).toBe(3);
		expect(await mockBgg.weightWrites(catanBggId)).toHaveLength(1);
	});

	test('S2 — negative: a vote that BGG answers with 200 and no poll never loses its chip', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		await mockBgg.setSignedOutVotePosts(true);
		const gamePage = new GamePage(page);

		await saveAdept(gamePage, id);
		await expect
			.poll(
				async () =>
					(
						await mockBgg.attempts(
							'weight',
							(attempt) => attempt.bggId === catanBggId && attempt.outcome === 'rejected'
						)
					).length,
				{
					message: 'Mock BGG records two rejected weight votes: the vote, and the repeat after a new login',
					timeout: 60_000,
				}
			)
			.toBeGreaterThanOrEqual(2);
		await gamePage.reload();

		await expect(gamePage.yoursCell('weight')).toHaveText('3 · Adept');
		await expect(gamePage.weightChip).toHaveText(/^(Pending|Failed)$/);
		expect(await mockBgg.weightWrites(catanBggId)).toHaveLength(0);
		expect(await ownerWeightAfterWrites(mockBgg, catanBggId)).toBeUndefined();
	});

	test('S3 — phone: the chip shows on the phone layout', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		await mockBgg.holdWrites('all');
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await saveAdept(gamePage, id);

		await expect(gamePage.yoursCell('weight')).toHaveText('3 · Adept');
		await expect(gamePage.weightChip).toHaveText(pendingWord);
		const value = await boxOf(gamePage.yoursCell('weight'));
		const chip = await boxOf(gamePage.weightChip);
		expect(chip.y).toBeGreaterThan(value.y);
	});
});
