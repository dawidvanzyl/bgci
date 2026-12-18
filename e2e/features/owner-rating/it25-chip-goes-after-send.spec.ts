import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { holdRatingSend, ownerRatingAfterWrites, pendingWord, waitUntilRatingSent } from '../../fixtures/ownerRating';
import type { MockBgg } from '../../fixtures/mockBgg';
import { GamePage } from '../../pages/GamePage';

async function saveEightWhileHeld(gamePage: GamePage, mockBgg: MockBgg, id: string): Promise<void> {
	await holdRatingSend(mockBgg);
	await gamePage.goto(id);
	await gamePage.openRatingSheet();
	await gamePage.pickWhole(8);
	await gamePage.saveRating();
	await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
	await expect(gamePage.ratingChip).toHaveText(pendingWord);
}

test.describe('Rating — the Pending chip goes after the send', { tag: ['@75IT25'] }, () => {
	test('S1 — the chip goes after the send', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7, weightVote: 2 });
		const gamePage = new GamePage(page);
		await saveEightWhileHeld(gamePage, mockBgg, id);

		await mockBgg.releaseWrites();
		await waitUntilRatingSent(gamePage, jobsDashboard);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChip).toBeHidden();
		const writes = await mockBgg.ratingWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(await ownerRatingAfterWrites(mockBgg, catanBggId)).toBe(8);
		expect(writes[0].keptFields).toBe(true);
	});

	test('S2 — negative: no send, no chip change', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7, weightVote: 2 });
		const gamePage = new GamePage(page);
		await saveEightWhileHeld(gamePage, mockBgg, id);

		await expect
			.poll(async () => (await mockBgg.attempts('rating')).filter((attempt) => attempt.outcome === null).length, {
				message: 'The held rating send reaches mock BGG',
			})
			.toBe(1);
		await gamePage.reload();
		await gamePage.reload();

		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		expect(await jobsDashboard.succeededCount('BGG rating')).toBe(0);
	});
});
