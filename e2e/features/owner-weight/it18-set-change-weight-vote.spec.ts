import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { addYoursText } from '../../fixtures/ownerRating';
import { weightLevelTexts } from '../../fixtures/ownerWeight';
import { addByHand, phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('Weight vote — the owner sets and changes it with no typing', { tag: ['@75IT18'] }, () => {
	test('S1 — desktop: add a weight vote from + Add yours', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.yoursCell('weight')).toHaveText(addYoursText);

		await gamePage.weightAdd.click();
		await gamePage.weightSheet.waitFor();

		await expect(gamePage.weightSheet).toHaveAccessibleName('Your weight vote');
		await expect(gamePage.weightLevels).toHaveText([...weightLevelTexts]);
		for (let n = 1; n <= 5; n++) {
			await expect(gamePage.weightLevel(n)).toHaveAttribute('aria-pressed', 'false');
		}
		await expect(gamePage.weightSheet.getByRole('textbox')).toHaveCount(0);

		await gamePage.pickLevel(3);
		await gamePage.saveWeight();

		await expect(gamePage.weightSheet).toBeHidden();
		await expect(gamePage.yoursCell('weight')).toHaveText('3 · Adept');
		await expect(gamePage.weightChange).toBeVisible();
		await expect(gamePage.yoursCell('rating')).toHaveText('8.5');
		await gamePage.reload();
		await expect(gamePage.yoursCell('weight')).toHaveText('3 · Adept');
	});

	test('S2 — phone: change a weight vote in the bottom sheet', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await expect(gamePage.weightChange).toHaveAccessibleName('Change your weight vote: 2 · Journeyman');
		await gamePage.weightChange.click();
		await gamePage.weightSheet.waitFor();

		await expect(gamePage.weightSheet).toHaveAccessibleName('Your weight vote');
		await expect(gamePage.weightLevels).toHaveText([...weightLevelTexts]);
		await expect(gamePage.weightLevel(2)).toHaveAttribute('aria-pressed', 'true');
		await expect(gamePage.weightClear).toBeVisible();
		await expect(gamePage.weightSave).toBeVisible();
		const clear = await gamePage.weightClear.boundingBox();
		const save = await gamePage.weightSave.boundingBox();
		expect(clear!.x).toBeLessThan(save!.x);

		await gamePage.pickLevel(3);
		await gamePage.saveWeight();

		await expect(gamePage.yoursCell('weight')).toHaveText('3 · Adept');
	});

	test('S3 — negative: Cancel changes nothing, and Save needs a level', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openWeightSheet();
		await expect(gamePage.weightSave).toBeDisabled();
		await gamePage.pickLevel(4);
		await gamePage.cancelWeightSheet();

		await expect(gamePage.weightSheet).toBeHidden();
		await expect(gamePage.yoursCell('weight')).toHaveText(addYoursText);
		expect(await mockBgg.attempts('weight')).toHaveLength(0);
		expect(await mockBgg.weightWrites(catanBggId)).toHaveLength(0);
	});

	test('S4 — negative: a level outside the five is refused', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { weightVote: 2 });

		for (const weightVote of [6, 2.5]) {
			const response = await request.put(`/api/games/${id}/owner-values/weight`, { data: { weightVote } });
			expect(response.status(), `A weight vote of ${weightVote}`).toBe(409);
			expect(await response.json()).toEqual({ reason: 'weight-vote-not-allowed' });
		}

		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.yoursCell('weight')).toHaveText('2 · Journeyman');
		await expect(gamePage.weightChip).toBeHidden();
		expect(await mockBgg.attempts('weight')).toHaveLength(0);
		expect(await mockBgg.weightWrites(catanBggId)).toHaveLength(0);
	});

	test('S5 — boundary: a hand game has no weight control', async ({ page, request }) => {
		const id = await addByHand(request, { name: 'Kitchen Table Classic' });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText('Kitchen Table Classic');
		await expect(gamePage.yoursSection).toBeHidden();
		await expect(gamePage.root.getByRole('button', { name: 'Add your weight vote' })).toHaveCount(0);
		await expect(gamePage.root.getByRole('button', { name: /^Change your weight vote/ })).toHaveCount(0);
	});
});
