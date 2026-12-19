import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { fullBggValues } from '../../fixtures/bggValues';
import { ageBoxNoteText, ageOptions, ageText } from '../../fixtures/ownerAge';
import { addYoursText } from '../../fixtures/ownerRating';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { addByHand, phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

const bggTexts = ['8 and up', '7.7', '108k', '2.32', 'Journeyman', 'Best with', 'BGG'];

test.describe('Age vote — the owner sets and changes it with no typing', { tag: ['@75IT20'] }, () => {
	test('S1 — desktop: add an age vote from + Add yours', async ({ page, request, mockBgg, jobsDashboard }) => {
		await mockBgg.setGameMetrics(catanBggId, fullBggValues);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.bggCell('age')).toContainText('8 and up');
		await expect(gamePage.yoursCell('age')).toHaveText(addYoursText);

		await gamePage.ageAdd.click();
		await gamePage.ageSheet.waitFor();

		await expect(gamePage.ageSheet).toHaveAccessibleName('Your age vote');
		await expect(gamePage.ageSheet).toContainText('Age, and up');
		await expect(gamePage.ageButtons).toHaveText(ageOptions.map(String));
		for (const n of ageOptions) {
			await expect(gamePage.ageButton(n)).toHaveAttribute('aria-pressed', 'false');
		}
		await expect(gamePage.ageBoxNote).toHaveText(ageBoxNoteText);
		await expect(gamePage.ageSheet.getByRole('textbox')).toHaveCount(0);
		for (const text of bggTexts) {
			await expect(gamePage.ageSheet).not.toContainText(text);
		}

		await gamePage.pickAge(10);
		await gamePage.saveAge();

		await expect(gamePage.ageSheet).toBeHidden();
		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
		await expect(gamePage.ageChange).toHaveAccessibleName('Change your age vote: 10 and up');
		await expect(gamePage.yoursCell('rating')).toHaveText('8.5');
		await gamePage.reload();
		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
	});

	test('S2 — phone: change an age vote in the bottom sheet', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { minAge: 8 });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.ageChange.click();
		await gamePage.ageSheet.waitFor();

		await expect(gamePage.ageSheet).toHaveAccessibleName('Your age vote');
		await expect(gamePage.ageButtons).toHaveText(ageOptions.map(String));
		await expect(gamePage.ageButton(8)).toHaveAttribute('aria-pressed', 'true');
		await expect(gamePage.ageClear).toBeVisible();
		await expect(gamePage.ageSave).toBeVisible();
		const clear = await gamePage.ageClear.boundingBox();
		const save = await gamePage.ageSave.boundingBox();
		expect(clear!.x).toBeLessThan(save!.x);

		await gamePage.pickAge(10);
		await gamePage.saveAge();

		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
	});

	test('S3 — negative: Cancel changes nothing, and Save needs an age', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openAgeSheet();
		await expect(gamePage.ageSave).toBeDisabled();
		await gamePage.pickAge(12);
		await gamePage.cancelAgeSheet();

		await expect(gamePage.ageSheet).toBeHidden();
		await expect(gamePage.yoursCell('age')).toHaveText(addYoursText);
		expect(await mockBgg.attempts('age')).toHaveLength(0);
		expect(await mockBgg.ageWrites(catanBggId)).toHaveLength(0);
	});

	test('S4 — negative: an age outside the twelve is refused', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { minAge: 8 });

		for (const ageVote of [7, 22, 10.5]) {
			const response = await request.put(`/api/games/${id}/owner-values/age`, { data: { ageVote } });
			expect(response.status(), `An age vote of ${ageVote}`).toBe(409);
			expect(await response.json()).toEqual({ reason: 'age-vote-not-allowed' });
		}

		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.yoursCell('age')).toHaveText(ageText(8));
		await expect(gamePage.ageChip).toBeHidden();
		expect(await mockBgg.attempts('age')).toHaveLength(0);
		expect(await mockBgg.ageWrites(catanBggId)).toHaveLength(0);
	});

	test('S5 — boundary: a hand game has no age control', async ({ page, request }) => {
		const id = await addByHand(request, { name: 'Kitchen Table Classic' });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText('Kitchen Table Classic');
		await expect(gamePage.yoursSection).toBeHidden();
		await expect(gamePage.root.getByRole('button', { name: 'Add your age vote' })).toHaveCount(0);
		await expect(gamePage.root.getByRole('button', { name: /^Change your age vote/ })).toHaveCount(0);
	});
});
