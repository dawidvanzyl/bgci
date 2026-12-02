import { expect, test } from '../../fixtures/base';
import { acceptedAddCollId, addCatanFromBgg, catanBggId, gameIdOf, waitForBggStatus } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

/** The message of a failed add attempt: the ids and the attempt number, followed by the original error. */
const failedAddMessage = (requestId: string, gameId: string, attempt: number): RegExp =>
	new RegExp(
		`^Write request ${requestId} \\(game ${gameId}, BGG id ${catanBggId}\\) failed on attempt ${attempt}: .*status 500`
	);

const attemptNumbers = (message: string): number[] =>
	[...message.matchAll(/attempt (\d+)/g)].map((match) => Number(match[1]));

test.describe('BGG job results — a failed attempt names its ids', { tag: ['@136IT3'] }, () => {
	test('S1 — every failed attempt names its ids', async ({ page, request, mockBgg, jobsDashboard }) => {
		const collection = new CollectionPage(page);
		await mockBgg.failNextWrites(3);
		await collection.goto();

		await addCatanFromBgg(collection);
		await waitForBggStatus(request, 'Catan', 'failed');
		await jobsDashboard.waitUntilFailed('BGG add');

		const gameId = await gameIdOf(request, 'Catan');
		const adds = await mockBgg.attempts('add', (attempt) => attempt.bggId === catanBggId);
		expect(adds.map((attempt) => attempt.outcome)).toEqual(['failed', 'failed', 'failed']);
		const username = adds[0].username ?? '';
		expect(username).not.toBe('');
		await jobsDashboard.openJob('BGG add');
		const requestId = await jobsDashboard.jobRequestId();

		await expect(jobsDashboard.failureMessages).toHaveCount(3);
		const messages = (await jobsDashboard.failureMessages.allTextContents()).map((message) => message.trim());
		for (const [index, attempt] of [3, 2, 1].entries()) {
			expect(messages[index]).toMatch(failedAddMessage(requestId, gameId, attempt));
			expect(attemptNumbers(messages[index])).toEqual([attempt]);
		}
		await expect(jobsDashboard.retryCards).toHaveCount(2);
		for (const card of await jobsDashboard.stateHistory.allTextContents()) {
			expect(card).not.toContain(username);
		}
	});

	test('S2 — a failed attempt that is followed by a success still names its ids', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const collection = new CollectionPage(page);
		await mockBgg.failNextWrites(1);
		await collection.goto();

		await addCatanFromBgg(collection);
		await waitForBggStatus(request, 'Catan', 'sent');
		await jobsDashboard.waitUntilSucceeded('BGG add');

		const gameId = await gameIdOf(request, 'Catan');
		const collId = await acceptedAddCollId(mockBgg, catanBggId);
		await jobsDashboard.openJob('BGG add');
		const requestId = await jobsDashboard.jobRequestId();

		await expect(jobsDashboard.failureMessages).toHaveCount(1);
		const message = ((await jobsDashboard.failureMessages.textContent()) ?? '').trim();
		expect(message).toMatch(failedAddMessage(requestId, gameId, 1));
		expect(attemptNumbers(message)).toEqual([1]);
		const result = await jobsDashboard.jobResult();
		expect(result.outcome).toBe(`added as collection item ${collId}`);
		expect(result.collectionItemId).toBe(collId);
	});
});
