import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { refreshedRatingLine } from '../../fixtures/ratingLine';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('BGG refresh — a game that is not due is not read again', { tag: ['@74IT4'] }, () => {
	test('S1 — a game read today is not read again the same day', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await runRefresh(jobsDashboard);
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });

		await runRefresh(jobsDashboard, 2);
		await collection.reload();

		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 7.1 · 52.9k'));
	});

	test('S2 — without the first run, the same change is applied', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });

		await runRefresh(jobsDashboard);
		await collection.reload();

		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 8.4 · 52.9k'));
	});
});
