import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { waitUntilAgeSent } from '../../fixtures/ownerAge';
import { addYoursText, clearedText, pendingWord } from '../../fixtures/ownerRating';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

test.describe('Age vote — clear an age vote', { tag: ['@75IT21'] }, () => {
	test('S1 — clear an age vote', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, minAge: 10 });
		await mockBgg.holdWrites('all');
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openAgeSheet();
		await gamePage.clearAgeVote();

		await expect(gamePage.ageSheet).toBeHidden();
		await expect(gamePage.yoursCell('age')).toHaveText(clearedText);
		await expect(gamePage.ageChip).toHaveText(pendingWord);
		await expect(gamePage.ageChange).toBeHidden();
		await gamePage.reload();
		await expect(gamePage.yoursCell('age')).toHaveText(clearedText);
		await expect(gamePage.ageChip).toHaveText(pendingWord);

		await mockBgg.releaseWrites();
		await waitUntilAgeSent(gamePage, jobsDashboard);

		const owner = await mockBgg.ownerValues(catanBggId);
		expect(owner.minAge ?? null).toBeNull();
		await expect(gamePage.yoursCell('age')).toHaveText(addYoursText);
		await expect(gamePage.ageChip).toBeHidden();
	});

	test('S2 — boundary: Clear vote is not offered with no vote', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openAgeSheet();

		await expect(gamePage.ageSave).toBeVisible();
		await expect(gamePage.ageClear).toBeHidden();
		await expect(gamePage.ageSheet.getByRole('button', { name: 'Clear vote' })).toHaveCount(0);
	});
});
