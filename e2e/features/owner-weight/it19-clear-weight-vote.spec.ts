import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { addYoursText, clearedText, pendingWord } from '../../fixtures/ownerRating';
import { ownerWeightAfterWrites, waitUntilWeightSent } from '../../fixtures/ownerWeight';
import { GamePage } from '../../pages/GamePage';

test.describe('Weight vote — clear a weight vote', { tag: ['@75IT19'] }, () => {
	test('S1 — clear a weight vote', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, weightVote: 2 });
		await mockBgg.holdWrites('all');
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openWeightSheet();
		await gamePage.clearWeightVote();

		await expect(gamePage.weightSheet).toBeHidden();
		await expect(gamePage.yoursCell('weight')).toHaveText(clearedText);
		await expect(gamePage.weightChip).toHaveText(pendingWord);
		await expect(gamePage.weightChange).toBeHidden();
		await gamePage.reload();
		await expect(gamePage.yoursCell('weight')).toHaveText(clearedText);
		await expect(gamePage.weightChip).toHaveText(pendingWord);

		await mockBgg.releaseWrites();
		await waitUntilWeightSent(gamePage, jobsDashboard);

		expect(await ownerWeightAfterWrites(mockBgg, catanBggId)).toBeNull();
		await expect(gamePage.yoursCell('weight')).toHaveText(addYoursText);
		await expect(gamePage.weightChip).toBeHidden();
	});

	test('S2 — boundary: Clear vote is not offered with no vote', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openWeightSheet();

		await expect(gamePage.weightSave).toBeVisible();
		await expect(gamePage.weightClear).toBeHidden();
		await expect(gamePage.weightSheet.getByRole('button', { name: 'Clear vote' })).toHaveCount(0);
	});
});
