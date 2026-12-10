import { expect, test } from '../../fixtures/base';
import { bggGame } from '../../fixtures/bggGames';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import type { BggGameMetrics } from '../../fixtures/mockBgg';
import { refreshedRatingLine } from '../../fixtures/ratingLine';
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

test.describe('BGG refresh — the card and the info view show the new values', { tag: ['@74IT3'] }, () => {
	test('S1 — every refreshed value reaches the card and the info view', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const oldDescription = bggGame(catanBggId).description;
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

		const hero = collection.infoHero;
		await expect(hero.locator('.info-hero-rating')).toHaveText('★ 8.4');
		await expect(hero.locator('.badge-difficulty')).toHaveText('Expert');
		await expect(hero).toContainText('⏱ 45–100 min');
		await expect(hero.locator('.badge-age')).toHaveText('13+');
		await expect(hero.locator('.badge-best-players')).toHaveText('★ Best 3–4p');
		const panel = collection.infoPanel;
		await expect(panel).toContainText(newDescription);
		await expect(panel.locator('.tag', { hasText: 'Economic' })).toBeVisible();
		await expect(panel.locator('.tag', { hasText: 'Network and Route Building' })).toBeVisible();
		for (const old of ['Journeyman', '60–120 min']) {
			await expect(hero).not.toContainText(old);
		}
		for (const old of [oldDescription, 'Negotiation', 'Dice Rolling', 'Trading']) {
			await expect(panel).not.toContainText(old);
		}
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
