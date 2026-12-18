import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import type { BggGameMetrics } from '../../fixtures/mockBgg';
import { refreshedRatingLine } from '../../fixtures/ratingLine';
import { storedGame } from '../../fixtures/storedGames';
import { CollectionPage } from '../../pages/CollectionPage';

const newDescription = 'Harbour masters chart a quieter coastline.';

const newMetrics: BggGameMetrics = {
	rating: 8.4,
	weight: 3.6,
	bestPlayerCountMin: 3,
	bestPlayerCountMax: 4,
	playTime: 75,
	minPlayTime: 45,
	maxPlayTime: 100,
	minAge: 13,
	description: newDescription,
	categories: ['Economic'],
	mechanics: ['Network and Route Building'],
};

test.describe('BGG refresh — the card and the game page show the new values', { tag: ['@74IT3'] }, () => {
	test('S1 — every refreshed value reaches the card and the game page', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, newMetrics);
		const card = collection.card('Catan');
		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 7.1 · 52.9k'));
		await expect(collection.weightLevel('Catan')).toHaveText('Journeyman');
		await expect(card).toContainText('90 min');

		await runRefresh(jobsDashboard);
		await collection.reload();

		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 8.4 · 52.9k'));
		await expect(collection.weightLevel('Catan')).toHaveText('Expert');
		await expect(card).toContainText('75 min');
		for (const old of ['★ 7.1', 'Journeyman', '90 min']) {
			await expect(card).not.toContainText(old, { useInnerText: true });
		}
		await expect(card).toContainText('1995');

		await collection.openInfo('Catan');

		const { gamePage } = collection;
		await expect(gamePage.heading).toHaveText('Catan');
		await expect(gamePage.bggCell('rating')).toContainText('8.4');
		await expect(gamePage.bggCell('weight')).toContainText('3.60');
		await expect(gamePage.bggCell('weight')).toContainText('Expert');
		await expect(gamePage.line).toContainText('75 min');
		await expect(gamePage.freshness).toHaveText(/^\s*Read from BGG/);
		expect(await storedGame(request, 'Catan')).toMatchObject({
			description: newDescription,
			categories: ['Economic'],
			mechanics: ['Network and Route Building'],
			minAge: 13,
			bestPlayerCountMin: 3,
			bestPlayerCountMax: 4,
			minPlayTimeMinutes: 45,
			maxPlayTimeMinutes: 100,
		});
	});

	test('S2 — the change survives a second reload', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });

		await runRefresh(jobsDashboard);
		await collection.reload();
		await collection.reload();

		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 8.4 · 52.9k'));
	});
});
