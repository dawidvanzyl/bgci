import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Rating count — a changed refresh shows when the game was updated', { tag: ['@74IT6'] }, () => {
	test('S1 — a changed rating adds `Updated from BGG today`', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
		await collection.openInfo('Catan');
		await expect(collection.infoHeroUpdated).toHaveText('52.9k ratings');
		await collection.closeModal();

		await runRefresh(jobsDashboard);
		await collection.reload();
		await collection.openInfo('Catan');

		await expect(collection.infoHeroUpdated).toHaveText('52.9k ratings · Updated from BGG today');
		await expect(collection.infoHeroRating).toHaveText('★ 8.4');
		const title = await collection.box(collection.infoHeroTitle);
		const line = await collection.box(collection.infoHeroUpdated);
		const badges = await collection.box(collection.infoHeroBadges);
		expect(line.top, 'the line is below the title').toBeGreaterThanOrEqual(title.bottom - 1);
		expect(badges.top, 'the badges are below the line').toBeGreaterThanOrEqual(line.bottom - 1);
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

		await expect(collection.infoHeroUpdated).toHaveText('53.1k ratings · Updated from BGG today');
		await expect(collection.infoHeroRating).toHaveText('★ 7.1');
	});
});
