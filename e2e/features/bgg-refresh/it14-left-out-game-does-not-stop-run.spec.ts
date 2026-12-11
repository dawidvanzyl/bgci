import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { azulBggId, catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { refreshedRatingLine } from '../../fixtures/ratingLine';
import { CollectionPage } from '../../pages/CollectionPage';

/** Catan and Azul from BGG, both due. BGG then changes both ratings and leaves Azul out of its answers. */
async function seedWithAzulLeftOut(page: Page, request: APIRequestContext, mockBgg: MockBgg): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentGame(collection, request, 'azul', 'Azul');
	await mockBgg.setGameMetrics(catanBggId, { rating: 8.4 });
	await mockBgg.setGameMetrics(azulBggId, { rating: 6.2 });
	await mockBgg.omitFromThing(azulBggId);
	return collection;
}

test.describe('BGG refresh — a game BGG leaves out does not stop the run', { tag: ['@74IT14'] }, () => {
	test('S1 — a game BGG leaves out does not stop the other', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedWithAzulLeftOut(page, request, mockBgg);

		await runRefresh(jobsDashboard);
		await collection.reload();

		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 8.4 · 52.9k'));
		await expect(collection.ratingBadge('Azul')).toHaveText(refreshedRatingLine('★ 7.8'));
	});

	test('S2 — the left-out game is read again by the next run', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedWithAzulLeftOut(page, request, mockBgg);
		await runRefresh(jobsDashboard);
		await collection.reload();
		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 8.4 · 52.9k'));
		await mockBgg.reset();
		await mockBgg.setGameMetrics(azulBggId, { rating: 6.2 });

		await runRefresh(jobsDashboard, 2);
		await collection.reload();

		await expect(collection.ratingBadge('Azul')).toHaveText(refreshedRatingLine('★ 6.2'));
		await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 8.4 · 52.9k'));
	});
});
