import { bggGame } from '../../fixtures/bggGames';
import { expect, test } from '../../fixtures/base';
import { addCatanFromBgg, catanBggId, seedFailedGame } from '../../fixtures/bggSeeds';
import { storedGame } from '../../fixtures/storedGames';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Queue BGG writes — a failing add makes three attempts and then fails', { tag: ['@86IT16'] }, () => {
	test('S1 — three attempts, then Failed', async ({ page, mockBgg, jobsDashboard }) => {
		const catan = bggGame(catanBggId);
		const collection = new CollectionPage(page);
		await mockBgg.failNextWrites(3);
		await collection.goto();

		await addCatanFromBgg(collection);
		await collection.reloadUntil(
			async () => (await collection.coverFlag('Catan').getAttribute('data-status')) === 'failed',
			'Catan shows the Failed flag'
		);
		await jobsDashboard.waitUntilFailed('BGG add');

		await expect(collection.coverFlag('Catan')).toHaveText('Failed');
		expect(await jobsDashboard.jobRows('BGG add').count()).toBeGreaterThan(0);
		const adds = await mockBgg.attempts('add');
		expect(adds).toHaveLength(3);
		for (const attempt of adds) {
			expect(attempt.bggId).toBe(catanBggId);
			expect(attempt.outcome).toBe('failed');
		}
		expect(await mockBgg.acceptedWrites()).toEqual([]);
		const card = collection.card('Catan');
		await expect(card).toContainText(String(catan.year));
		await expect(card).toContainText(catan.rating.toFixed(1));
		await expect(card).toContainText(`${catan.minPlayers}–${catan.maxPlayers} pl`);
		await expect(card).toContainText(`${catan.playTime} min`);
	});

	test('S2 — the Failed game keeps its details', async ({ page, request, mockBgg, jobsDashboard }) => {
		const catan = bggGame(catanBggId);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedFailedGame(collection, request, mockBgg, jobsDashboard, 'catan', 'Catan');

		const stored = await storedGame(request, 'Catan');
		expect(stored.description).toBe(catan.description);
		expect(stored.designers).toEqual(catan.designers);
		expect(stored.publishers).toEqual(catan.publishers);
	});
});
