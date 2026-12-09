import { expect, test } from '../../fixtures/base';
import { runStoppedRefresh, stoppedRefreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { refreshedRatingLine } from '../../fixtures/ratingLine';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('BGG refresh — an unavailable BGG changes nothing', { tag: ['@74IT21'] }, () => {
	test('S1 — the game keeps its old rating', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
		await mockBgg.setAvailable(false);

		await runStoppedRefresh(jobsDashboard);
		await collection.reload();

		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 7.1 · 52.9k'));
		expect(await jobsDashboard.succeededCount('BGG refresh')).toBe(0);
	});
});
