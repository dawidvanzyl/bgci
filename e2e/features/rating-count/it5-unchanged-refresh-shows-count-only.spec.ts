import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

/** The Rating cell holds the rating and the count, with no change note and no rank. */
async function expectCountOnly(collection: CollectionPage): Promise<void> {
	const rating = collection.gamePage.bggCell('rating');
	await expect(rating).toContainText('7.1');
	await expect(rating).toContainText('52.9k ratings');
	await expect(rating).not.toContainText('updated today', { useInnerText: true });
	await expect(rating).not.toContainText('512', { useInnerText: true });
}

test.describe('Rating count — an unchanged refresh shows the count only', { tag: ['@74IT5'] }, () => {
	test('S1 — an unchanged refresh shows the count only', async ({ page, request, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');

		await runRefresh(jobsDashboard);
		await collection.reload();
		await collection.openInfo('Catan');

		await expectCountOnly(collection);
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

		await expectCountOnly(collection);
	});
});
