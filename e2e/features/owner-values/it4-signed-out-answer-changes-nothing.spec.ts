import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { addCatanAndImport, catanOwnerValues, expectCatanYours } from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

test.describe('Yours — a signed-out vote answer changes nothing', { tag: ['@75IT4'] }, () => {
	test('S1 — a signed-out vote answer changes nothing, and the BGG values still refresh', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, catanOwnerValues);
		await mockBgg.setOwnerValues(catanBggId, {
			rating: 6,
			weightVote: 4,
			playerCountVotes: { '3': 'best' },
			minAge: 12,
		});
		await mockBgg.setSignedOutVotes(true);
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expectCatanYours(gamePage);

		await runRefresh(jobsDashboard);
		await gamePage.reload();

		await expectCatanYours(gamePage);
		await expect(gamePage.yoursSection.getByRole('cell')).toHaveCount(4);
		await expect(gamePage.yoursEmpty).toHaveCount(0);
		await expect(gamePage.bggCell('rating')).toContainText('8.4');
	});
});
