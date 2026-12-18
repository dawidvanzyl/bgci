import { expect, test } from '../../fixtures/base';
import { catanBggId, waitForBggStatus } from '../../fixtures/bggSeeds';
import { stoppedRefreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { addCatanAndImport, catanOwnerValues, expectCatanYours, noYoursText } from '../../fixtures/ownerValues';
import { addFromBggByApi } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('Yours — the import of the add shows the values', { tag: ['@75IT6'] }, () => {
	test('S1 — the import of the add shows the values', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, catanOwnerValues);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expectCatanYours(gamePage);
		expect(await jobsDashboard.succeededCount('BGG refresh')).toBe(0);
	});

	test('S2 — a failed add imports nothing', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);
		await mockBgg.setOwnerValues(catanBggId, catanOwnerValues);
		await mockBgg.failNextWrites(3);
		const id = await addFromBggByApi(request, catanBggId);
		await waitForBggStatus(request, 'Catan', 'failed');
		await jobsDashboard.waitUntilFailed('BGG add');
		// With one BGG queue worker, a wrongly queued import would run in this time.
		await new Promise((resolve) => setTimeout(resolve, 5000));
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.yoursEmpty).toHaveText(noYoursText);
		await expect(gamePage.yoursTable).toHaveCount(0);
		expect(await jobsDashboard.jobCountInAnyState('BGG owner import')).toBe(0);
	});
});
