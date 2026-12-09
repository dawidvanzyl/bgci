import { expect, test } from '../../fixtures/base';
import { runStoppedRefresh, stoppedRefreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { refreshedRatingLine } from '../../fixtures/ratingLine';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('BGG refresh — the retried run refreshes the game once BGG is back', { tag: ['@74IT22'] }, () => {
	test('S1 — the retried run applies the change', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
		await mockBgg.setAvailable(false);
		await runStoppedRefresh(jobsDashboard);
		await collection.reload();
		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 7.1 · 52.9k'));

		await mockBgg.setAvailable(true);
		await jobsDashboard.retryFailed('BGG refresh');
		await jobsDashboard.waitUntilSucceeded('BGG refresh');
		await collection.reload();

		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 8.4 · 52.9k'));
		await jobsDashboard.waitUntilNotFailed('BGG refresh');
	});
});
