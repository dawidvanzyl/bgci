import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { boxOf } from '../../fixtures/bggValues';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { addYoursText } from '../../fixtures/ownerRating';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

async function expectRatingOnly(page: Page): Promise<GamePage> {
	const gamePage = new GamePage(page);
	await expect(gamePage.yoursHeadings).toHaveText(['Rating', 'Weight']);
	await expect(gamePage.yoursCell('rating')).toHaveText('8.5');
	await expect(gamePage.yoursCell('weight')).toHaveText(addYoursText);
	await expect(gamePage.yoursTable.getByRole('cell')).toHaveCount(2);
	for (const key of ['players', 'age'] as const) {
		await expect(gamePage.yoursCell(key)).toHaveCount(0);
	}
	for (const name of ['Player count', 'Age']) {
		await expect(gamePage.yoursHeadings.filter({ hasText: name })).toHaveCount(0);
	}
	const cells = await gamePage.yoursTable.getByRole('cell').allTextContents();
	for (const text of cells) {
		expect(text.trim()).not.toBe('');
		expect(text.trim()).not.toMatch(/^[-–—]$/);
	}
	await expect(gamePage.yoursSection).not.toContainText('No BGG votes yet');
	await expect(gamePage.yoursEmpty).toHaveCount(0);
	await expect(gamePage.heading).toHaveText('Catan');
	await expect(page.getByTestId('state-error')).toHaveCount(0);
	return gamePage;
}

test.describe('Yours — a missing value is left out', { tag: ['@75IT50'] }, () => {
	test('S1 — desktop: a rating only', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });

		await new GamePage(page).goto(id);

		await expectRatingOnly(page);
		await expect(page.getByTestId('yours-rating')).toHaveText('8.5');
	});

	test('S2 — phone: a rating only', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5 });
		await page.setViewportSize(phoneViewport);

		await new GamePage(page).goto(id);

		const gamePage = await expectRatingOnly(page);
		const heading = await boxOf(gamePage.yoursHeadings.first());
		const cell = await boxOf(gamePage.yoursCell('rating'));
		expect(cell.y).toBeGreaterThan(heading.y);
	});
});
