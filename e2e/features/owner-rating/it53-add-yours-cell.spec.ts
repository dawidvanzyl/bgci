import { expect, test } from '../../fixtures/base';
import { addCatanAndImport, catanYoursTexts, noYoursText } from '../../fixtures/ownerValues';
import { addYoursText } from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

async function expectAddYoursCell(gamePage: GamePage): Promise<void> {
	await expect(gamePage.yoursHeadings).toHaveText(['Rating', 'Weight', 'Age']);
	await expect(gamePage.yoursCell('rating')).toHaveText(addYoursText);
	await expect(gamePage.ratingChip).toBeHidden();
	await expect(gamePage.yoursCell('weight')).toHaveText(catanYoursTexts.weight);
	await expect(gamePage.yoursCell('age')).toHaveText(addYoursText);
	await expect(gamePage.root).not.toContainText(noYoursText);
}

test.describe('Rating — a vote and no rating shows + Add yours', { tag: ['@75IT53'] }, () => {
	test('S1 — desktop: + Add yours in the Rating cell', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expectAddYoursCell(gamePage);
	});

	test('S2 — control: a rating shows its value and Change, not + Add yours', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2, rating: 8 });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.ratingChange).toHaveAccessibleName('Change your rating: 8.0');
		await expect(gamePage.yoursCell('rating')).not.toContainText(addYoursText);
	});

	test('S3 — phone: the same', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expectAddYoursCell(gamePage);
	});
});
