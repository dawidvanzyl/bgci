import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { failedWord, saveRatingEight } from '../../fixtures/ownerRating';
import { GamePage } from '../../pages/GamePage';

test.describe('Rating — a waiting rating is sent when BGG returns', { tag: ['@75IT38'] }, () => {
	test('S1 — sent when BGG returns', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(90_000);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		await mockBgg.setAvailable(false);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await saveRatingEight(gamePage);
		await expect
			.poll(
				async () => {
					await gamePage.reload();
					return gamePage.valuesPending.count();
				},
				{ message: 'The pend callout shows', timeout: 15_000 }
			)
			.toBe(1);

		await mockBgg.setAvailable(true);
		const chips: string[] = [];
		await expect
			.poll(
				async () => {
					await gamePage.reload();
					chips.push(...(await gamePage.ratingChip.allTextContents()).map((chip) => chip.trim()));
					return gamePage.ratingChip.count();
				},
				{ message: 'The rating chip is gone', timeout: 20_000 }
			)
			.toBe(0);

		await expect(gamePage.yoursCell('rating')).toHaveText('8.0');
		await expect(gamePage.valuesPending).toBeHidden();
		await expect(gamePage.valuesFailed).toBeHidden();
		const writes = await mockBgg.ratingWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(Number(writes[0].rating)).toBe(8);
		expect(chips).not.toContain(failedWord);
	});
});
