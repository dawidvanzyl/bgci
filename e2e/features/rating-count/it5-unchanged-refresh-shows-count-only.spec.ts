import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Rating count — an unchanged refresh shows the count only', { tag: ['@74IT5'] }, () => {
	test('S1 — an unchanged refresh shows the count only', async ({ page, request, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');

		await runRefresh(jobsDashboard);
		await collection.reload();
		await collection.openInfo('Catan');

		await expect(collection.infoHeroUpdated).toHaveText('52.9k ratings');
		await expect(collection.infoHero).not.toContainText('Updated from BGG', { useInnerText: true });
		await expect(collection.infoHeroRating).toHaveText('★ 7.1');
		await expect(collection.infoHero).not.toContainText('512', { useInnerText: true });
	});

	test('S2 — the line stays the same after a second reload', async ({ page, request, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');

		await runRefresh(jobsDashboard);
		await collection.reload();
		await collection.reload();
		await collection.openInfo('Catan');

		await expect(collection.infoHeroUpdated).toHaveText('52.9k ratings');
		await expect(collection.infoHero).not.toContainText('Updated from BGG', { useInnerText: true });
	});
});
