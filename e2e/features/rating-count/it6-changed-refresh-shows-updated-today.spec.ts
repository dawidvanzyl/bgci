import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Rating count — a changed refresh shows when the game was updated', { tag: ['@74IT6'] }, () => {
	test('S1 — a changed rating adds `updated today`', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
		const rating = collection.gamePage.bggCell('rating');
		await collection.openInfo('Catan');
		await expect(rating).toContainText('52.9k ratings');
		await expect(rating).not.toContainText('updated today', { useInnerText: true });
		await collection.backToShelf();

		await runRefresh(jobsDashboard);
		await collection.reload();
		await collection.openInfo('Catan');

		await expect(rating).toContainText('52.9k ratings · updated today');
		await expect(rating).toContainText('8.4');
		const heading = await collection.box(collection.gamePage.heading);
		const cell = await collection.box(rating);
		expect(cell.top, 'the BGG table is below the heading').toBeGreaterThanOrEqual(heading.bottom - 1);
	});

	test('S2 — a changed rating count alone also counts as a change', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { ratingCount: 53100 });

		await runRefresh(jobsDashboard);
		await collection.reload();
		await collection.openInfo('Catan');

		await expect(collection.gamePage.bggCell('rating')).toContainText('53.1k ratings · updated today');
		await expect(collection.gamePage.bggCell('rating')).toContainText('7.1');
	});
});
