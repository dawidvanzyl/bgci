import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { addYoursText } from '../../fixtures/ownerRating';
import { importByRefresh } from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

test.describe('Yours — the maximum age is not my age', { tag: ['@75IT2'] }, () => {
	test('S1 — the maximum age is not my age', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const id = await importByRefresh(request, mockBgg, jobsDashboard, { minAge: 10, maxAge: 14 });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.yoursCell('age')).toHaveText('10 and up');
		await expect(gamePage.yoursTable).not.toContainText('14');
	});

	test('S2 — a maximum age alone gives no age', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const id = await importByRefresh(request, mockBgg, jobsDashboard, { rating: 7, maxAge: 14 });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
		await expect(gamePage.yoursCell('age')).toHaveText(addYoursText);
		await expect(gamePage.yoursTable).not.toContainText('14');
	});
});
