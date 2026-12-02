import { expect, test } from '../../fixtures/base';
import {
	acceptedAddCollId,
	addCatanFromBgg,
	catanBggId,
	catanItem,
	gameIdOf,
	waitForBggStatus,
} from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('BGG job results — a successful add shows what it did', { tag: ['@136IT1'] }, () => {
	test('S1 — a new add shows its result', async ({ page, request, mockBgg, jobsDashboard }) => {
		const collection = new CollectionPage(page);
		await collection.goto();

		await addCatanFromBgg(collection);
		await waitForBggStatus(request, 'Catan', 'sent');
		await jobsDashboard.waitUntilSucceeded('BGG add');

		const gameId = await gameIdOf(request, 'Catan');
		const collId = await acceptedAddCollId(mockBgg, catanBggId);
		const [write] = (await mockBgg.acceptedWrites()).filter((entry) => entry.collId === collId);
		await jobsDashboard.openJob('BGG add');
		const requestId = await jobsDashboard.jobRequestId();
		const result = await jobsDashboard.jobResult();

		expect(result.gameId).toBe(gameId);
		expect(result.bggId).toBe(catanBggId);
		expect(result.name).toBe('Catan');
		expect(result.collectionItemId).toBe(collId);
		expect(result.account).toBe('owner');
		expect(result.outcome).toBe(`added as collection item ${collId}`);
		expect(result.requestId).toBe(requestId);
		expect(result.text).not.toContain(write.username);
	});

	test('S2 — an add that BGG already lists says so', async ({ page, request, mockBgg, jobsDashboard }) => {
		const collection = new CollectionPage(page);
		await mockBgg.setCollection([catanItem]);
		await collection.goto();

		await addCatanFromBgg(collection);
		await waitForBggStatus(request, 'Catan', 'sent');
		await jobsDashboard.waitUntilSucceeded('BGG add');
		await jobsDashboard.openJob('BGG add');

		const adds = (await mockBgg.acceptedWrites()).filter(
			(write) => write.action === 'add' && write.bggId === catanBggId
		);
		expect(adds).toEqual([]);
		const result = await jobsDashboard.jobResult();
		expect(result.collectionItemId).toBe(catanItem.collId);
		expect(result.outcome).toBe(`already in the BGG collection as item ${catanItem.collId}`);
	});
});
