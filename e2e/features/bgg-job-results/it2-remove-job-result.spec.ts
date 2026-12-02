import { expect, test } from '../../fixtures/base';
import { acceptedAddCollId, catanBggId, gameIdOf, isRemoveOf, seedSentGame } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('BGG job results — a successful remove shows what it did', { tag: ['@136IT2'] }, () => {
	test('S1 — a remove shows its result', async ({ page, request, mockBgg, jobsDashboard }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		const gameId = await gameIdOf(request, 'Catan');
		const addedCollId = await acceptedAddCollId(mockBgg, catanBggId);

		await collection.remove('Catan');
		await jobsDashboard.waitUntilSucceeded('BGG remove');

		const removes = await mockBgg.attempts('remove', isRemoveOf(addedCollId));
		expect(removes.map((attempt) => attempt.outcome)).toEqual(['accepted']);
		await jobsDashboard.openJob('BGG remove');
		const requestId = await jobsDashboard.jobRequestId();
		const result = await jobsDashboard.jobResult();

		expect(result.gameId).toBe(gameId);
		expect(result.bggId).toBe(catanBggId);
		expect(result.collectionItemId).toBe(addedCollId);
		expect(result.account).toBe('owner');
		expect(result.outcome).toBe(`removed collection item ${addedCollId}`);
		expect(result.requestId).toBe(requestId);
	});

	test('S2 — a remove of an item BGG no longer lists says so', async ({ page, request, mockBgg, jobsDashboard }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		const gameId = await gameIdOf(request, 'Catan');
		await mockBgg.setCollectionLookup(false);

		await collection.remove('Catan');
		await jobsDashboard.waitUntilSucceeded('BGG remove');
		await jobsDashboard.openJob('BGG remove');

		expect((await mockBgg.acceptedWrites()).filter((write) => write.action === 'remove')).toEqual([]);
		const result = await jobsDashboard.jobResult();
		expect(result.outcome).toBe('already gone from the BGG collection');
		expect(result.gameId).toBe(gameId);
		expect(result.bggId).toBe(catanBggId);
	});
});
