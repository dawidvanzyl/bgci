import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import {
	addCatanAndImport,
	catanOwnerValues,
	expectCatanYours,
	importByRefresh,
	noYoursText,
} from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

test.describe('Yours — the refresh imports my four values', { tag: ['@75IT1'] }, () => {
	test('S1 — the refresh imports the four values', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.yoursEmpty).toHaveText(noYoursText);

		await mockBgg.setOwnerValues(catanBggId, catanOwnerValues);
		await runRefresh(jobsDashboard);
		await gamePage.reload();

		await expectCatanYours(gamePage);
		await expect(gamePage.yoursEmpty).toHaveCount(0);
	});

	test('S2 — the values persist', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const id = await importByRefresh(request, mockBgg, jobsDashboard, catanOwnerValues);
		await mockBgg.setOwnerValues(catanBggId, { rating: 6 });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);
		await gamePage.reload();

		await expect(gamePage.yoursCell('rating')).toHaveText('8.5');
	});
});
