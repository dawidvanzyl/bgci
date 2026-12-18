import { expect, test } from '../../fixtures/base';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

test.describe('Yours — a rating that is not a whole number or a half shows as it is', { tag: ['@75IT13'] }, () => {
	test('S1 — 7.3 shows as it is', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7.3 });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.yoursCell('rating')).toHaveText('7.3');
	});

	test('S2 — a whole number shows one decimal (control)', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 7 });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.yoursCell('rating')).toHaveText('7.0');
	});
});
