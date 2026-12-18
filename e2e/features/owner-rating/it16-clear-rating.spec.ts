import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { catanYoursTexts, addCatanAndImport, noYoursText } from '../../fixtures/ownerValues';
import {
	addYoursText,
	clearedText,
	holdRatingSend,
	ownerRatingAfterWrites,
	pendingWord,
	waitUntilRatingSent,
} from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

const weightText = catanYoursTexts.weight;

test.describe('Rating — clear rating', { tag: ['@75IT16'] }, () => {
	test('S1 — desktop: the clear shows Cleared while it waits', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, weightVote: 2 });
		await holdRatingSend(mockBgg);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await gamePage.clearRating();

		await expect(gamePage.yoursCell('rating')).toHaveText(clearedText);
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
		await expect(gamePage.ratingChange).toBeHidden();
		await gamePage.reload();
		await expect(gamePage.yoursCell('rating')).toHaveText(clearedText);
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
	});

	test('S2 — after the clear is sent, the cell offers + Add yours', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, weightVote: 2 });
		await holdRatingSend(mockBgg);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await gamePage.openRatingSheet();
		await gamePage.clearRating();
		await expect(gamePage.yoursCell('rating')).toHaveText(clearedText);

		await mockBgg.releaseWrites();
		await waitUntilRatingSent(gamePage, jobsDashboard);

		await expect(gamePage.yoursCell('rating')).toHaveText(addYoursText);
		await expect(gamePage.ratingChip).toBeHidden();
		await expect(gamePage.yoursCell('weight')).toHaveText(weightText);
		expect(await ownerRatingAfterWrites(mockBgg, catanBggId)).toBeNull();
		const writes = await mockBgg.ratingWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(Number(writes[0].rating)).toBe(0);
		expect(writes[0].keptFields).toBe(true);
		const games = (await (await request.get('/api/games')).json()) as { id: string }[];
		expect(games.some((game) => game.id === id)).toBe(true);
	});

	test('S3 — phone: Clear rating in the bottom sheet footer', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, weightVote: 2 });
		await holdRatingSend(mockBgg);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await expect(gamePage.ratingClear).toBeVisible();
		await expect(gamePage.ratingSave).toBeVisible();
		await gamePage.clearRating();

		await expect(gamePage.yoursCell('rating')).toHaveText(clearedText);
		await expect(gamePage.ratingChip).toHaveText(pendingWord);
	});

	test('S4 — boundary: the only value cleared gives the line', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });
		await holdRatingSend(mockBgg);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openRatingSheet();
		await gamePage.clearRating();

		await expect(gamePage.yoursCell('rating')).toHaveText(clearedText);
		await expect(gamePage.ratingChip).toHaveText(pendingWord);

		await mockBgg.releaseWrites();
		await waitUntilRatingSent(gamePage, jobsDashboard);

		await expect(gamePage.yoursTable).toBeHidden();
		await expect(gamePage.yoursEmpty).toHaveText(noYoursText);
		await expect(gamePage.yoursAdd).toHaveCount(1);
		await expect(gamePage.yoursAdd).toHaveText('Add yours');
	});
});
