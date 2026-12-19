import { expect, test } from '../../fixtures/base';
import { addCatanAndImport, noYoursText } from '../../fixtures/ownerValues';
import { addYoursText, waitUntilRatingSent } from '../../fixtures/ownerRating';
import { addByHand, phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

async function expectLineOpensTable(gamePage: GamePage): Promise<void> {
	await expect(gamePage.yoursEmpty).toHaveText(noYoursText);
	await expect(gamePage.yoursAdd).toHaveCount(1);
	await expect(gamePage.yoursAdd).toHaveText('Add yours');

	await gamePage.yoursAdd.click();

	await expect(gamePage.yoursEmpty).toBeHidden();
	await expect(gamePage.yoursTable).toBeVisible();
	await expect(gamePage.yoursHeadings.first()).toHaveText('Rating');
	await expect(gamePage.yoursCell('rating')).toHaveText(addYoursText);
	await expect(gamePage.yoursCell('weight')).toHaveText(addYoursText);
	await expect(gamePage.yoursTable.getByRole('cell')).toHaveCount(2);
}

test.describe('Rating — the Add yours line opens the table', { tag: ['@75IT52'] }, () => {
	test("S1 — desktop: the line's button opens the table", async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await expectLineOpensTable(gamePage);
	});

	test('S2 — the + Add yours cell opens the rating sheet', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await gamePage.yoursAdd.click();

		await gamePage.ratingAdd.click();
		await gamePage.ratingSheet.waitFor();

		for (let n = 1; n <= 10; n++) {
			await expect(gamePage.ratingWhole(n)).toHaveAttribute('aria-pressed', 'false');
		}
		await expect(gamePage.ratingSave).toBeDisabled();
		await gamePage.pickWhole(7);
		await gamePage.saveRating();
		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await waitUntilRatingSent(gamePage, jobsDashboard);
	});

	test('S3 — phone: the same', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await expectLineOpensTable(gamePage);
	});

	test('S4 — boundary: a hand game has no Add yours', async ({ page, request }) => {
		const id = await addByHand(request, { name: 'Kitchen Table Classic' });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText('Kitchen Table Classic');
		await expect(gamePage.yoursAdd).toBeHidden();
		await expect(gamePage.ratingAdd).toBeHidden();
		await expect(gamePage.ratingChange).toBeHidden();
		await expect(gamePage.root.getByRole('button', { name: 'Change your rating' })).toHaveCount(0);
	});
});
