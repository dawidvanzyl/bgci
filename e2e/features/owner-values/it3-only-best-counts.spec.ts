import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { importByRefresh } from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

test.describe('Yours — only Best answers count', { tag: ['@75IT3'] }, () => {
	test('S1 — only Best answers count', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const id = await importByRefresh(request, mockBgg, jobsDashboard, {
			playerCountVotes: { '4': 'best', '5': 'recommended', '6': 'notRecommended' },
		});
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.yoursCell('players')).toHaveText('Best with 4');
		await expect(gamePage.yoursCell('players')).not.toContainText('5');
		await expect(gamePage.yoursCell('players')).not.toContainText('6');
	});

	test('S2 — several Best answers', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const id = await importByRefresh(request, mockBgg, jobsDashboard, {
			playerCountVotes: { '3': 'best', '4': 'best', '5': 'recommended' },
		});
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.yoursCell('players')).toHaveText('Best with 3, 4');
	});
});
