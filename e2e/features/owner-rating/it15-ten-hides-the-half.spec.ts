import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { ownerRatingAfterWrites, waitUntilRatingSent } from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — 10 has no half', { tag: ['@75IT15'] }, () => {
	test('S1 — desktop: 10 hides the half', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await gamePage.pickWhole(10);

		await expect(gamePage.ratingHalf).toBeHidden();
		await expect(gamePage.ratingValue).toHaveText('10.0');
	});

	test('S2 — control: 9 offers the half', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await gamePage.pickWhole(9);

		await expect(gamePage.ratingHalf).toBeVisible();
		await expect(gamePage.ratingHalf).toHaveAttribute('aria-pressed', 'false');
		await gamePage.toggleHalf();
		await expect(gamePage.ratingValue).toHaveText('9.5');
	});

	test('S3 — boundary: a half picked first is dropped at 10', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await gamePage.pickWhole(9);
		await gamePage.toggleHalf();
		await expect(gamePage.ratingValue).toHaveText('9.5');
		await gamePage.pickWhole(10);
		await expect(gamePage.ratingHalf).toBeHidden();
		await expect(gamePage.ratingValue).toHaveText('10.0');
		await gamePage.saveRating();

		await expect(gamePage.yoursCell('rating')).toHaveText('10.0');
		await waitUntilRatingSent(gamePage, jobsDashboard);
		expect(await ownerRatingAfterWrites(mockBgg, catanBggId)).toBe(10);
		for (const write of await mockBgg.ratingWrites(catanBggId)) {
			expect(Number(write.rating)).not.toBe(10.5);
		}
	});

	test('S4 — phone: 10 hides the half', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await gamePage.pickWhole(10);

		await expect(gamePage.ratingHalf).toBeHidden();
		await expect(gamePage.ratingValue).toHaveText('10.0');
	});
});
