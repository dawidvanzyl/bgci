import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, waitForBggStatus } from '../../fixtures/bggSeeds';
import { addCatanWithValues, boxOf, edgeTolerance, fullBggValues } from '../../fixtures/bggValues';
import { GamePage } from '../../pages/GamePage';

test.describe('BGG table — the desktop game page shows the BGG values', { tag: ['@75IT8'] }, () => {
	test('S1 — the desktop table shows the four BGG values with their notes', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.bggTable.getByRole('heading', { name: 'BGG' })).toBeVisible();
		await expect(gamePage.bggHeadings).toHaveText(['Rating', 'Weight', 'Player count', 'Age']);
		await expect(gamePage.bggCell('rating')).toContainText('7.7');
		await expect(gamePage.bggNote('rating')).toContainText('108k ratings');
		await expect(gamePage.bggCell('weight')).toContainText('2.32');
		await expect(gamePage.bggNote('weight')).toHaveText('Journeyman');
		await expect(gamePage.bggCell('players')).toContainText('Best with 4, 5');
		await expect(gamePage.bggNote('players')).toHaveText('The box says 2–7');
		await expect(gamePage.bggCell('age')).toContainText('8 and up');
		await expect(gamePage.bggNote('age')).toHaveText('The box says 10+');
		const tops = [
			(await boxOf(gamePage.bggCell('rating'))).y,
			(await boxOf(gamePage.bggCell('weight'))).y,
			(await boxOf(gamePage.bggCell('players'))).y,
			(await boxOf(gamePage.bggCell('age'))).y,
		];
		expect(Math.max(...tops) - Math.min(...tops)).toBeLessThanOrEqual(edgeTolerance);
	});

	test('S2 — the values are the stored values, not a live read', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg, fullBggValues);
		await mockBgg.setGameMetrics(catanBggId, { bestPlayerCounts: ['3'], communityAge: 12 });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);
		await gamePage.reload();

		await expect(gamePage.bggCell('players')).toContainText('Best with 4, 5');
		await expect(gamePage.bggCell('age')).toContainText('8 and up');
	});

	test('S3 — a game on the shelf gets the values at its next refresh', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const id = await addCatanWithValues(request, mockBgg, {
			...fullBggValues,
			bestPlayerCounts: [],
			communityAge: null,
		});
		await waitForBggStatus(request, 'Catan', 'sent');
		await mockBgg.setGameMetrics(catanBggId, { bestPlayerCounts: ['4', '5'], communityAge: 8 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.bggCell('players')).toContainText('No BGG votes yet');
		await expect(gamePage.bggCell('age')).toContainText('No BGG votes yet');

		await runRefresh(jobsDashboard);
		await gamePage.reload();

		await expect(gamePage.bggCell('players')).toContainText('Best with 4, 5');
		await expect(gamePage.bggCell('age')).toContainText('8 and up');
	});
});
