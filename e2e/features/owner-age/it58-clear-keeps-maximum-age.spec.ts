import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { waitUntilAgeSent } from '../../fixtures/ownerAge';
import { addYoursText } from '../../fixtures/ownerRating';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

const retryTimeoutMs = 60_000;

test.describe('Age vote — clearing keeps a maximum age set on the BGG website', { tag: ['@75IT58'] }, () => {
	test('S1 — a clear keeps the maximum age', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, minAge: 10, maxAge: 14 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openAgeSheet();
		await gamePage.clearAgeVote();
		await waitUntilAgeSent(gamePage, jobsDashboard);

		const owner = await mockBgg.ownerValues(catanBggId);
		expect(owner.minAge ?? null).toBeNull();
		expect(owner.maxAge).toBe(14);
		const writes = await mockBgg.ageWrites(catanBggId);
		expect(writes).toHaveLength(2);
		expect(writes[0].clear).toBe(true);
		expect(writes[1].clear).toBeFalsy();
		expect(writes[1].minAge).toBeUndefined();
		expect(writes[1].maxAge).toBe(14);
		await expect(gamePage.yoursCell('age')).toHaveText(addYoursText);
		await expect(gamePage.ageChip).toBeHidden();
		await expect(gamePage.yoursTable).not.toContainText('14');
	});

	test('S2 — control: a clear with no maximum age sends only the clear', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, minAge: 10 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openAgeSheet();
		await gamePage.clearAgeVote();
		await waitUntilAgeSent(gamePage, jobsDashboard);

		const owner = await mockBgg.ownerValues(catanBggId);
		expect(owner.minAge ?? null).toBeNull();
		expect(owner.maxAge ?? null).toBeNull();
		const writes = await mockBgg.ageWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(writes[0].clear).toBe(true);
	});

	test('S3 — negative: the maximum age survives a failed re-answer and the retry', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, minAge: 10, maxAge: 14 });
		await mockBgg.holdWrites('next');
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openAgeSheet();
		await gamePage.clearAgeVote();
		await expect
			.poll(
				async () =>
					(await mockBgg.attempts('age', (attempt) => attempt.bggId === catanBggId && attempt.outcome === null)).length,
				{ message: 'The clear waits at mock BGG', timeout: 30_000 }
			)
			.toBe(1);
		await mockBgg.failNextWrites(1);
		await mockBgg.releaseWrites();
		await jobsDashboard.waitUntilSucceeded('BGG age vote', 1, { timeout: retryTimeoutMs });

		const attempts = await mockBgg.attempts('age', (attempt) => attempt.bggId === catanBggId);
		expect(attempts.map(({ outcome, clear, minAge, maxAge }) => ({ outcome, clear, minAge, maxAge }))).toEqual([
			{ outcome: 'accepted', clear: true, minAge: undefined, maxAge: undefined },
			{ outcome: 'failed', clear: undefined, minAge: undefined, maxAge: 14 },
			{ outcome: 'accepted', clear: true, minAge: undefined, maxAge: undefined },
			{ outcome: 'accepted', clear: undefined, minAge: undefined, maxAge: 14 },
		]);
		await waitUntilAgeSent(gamePage, jobsDashboard);
		const owner = await mockBgg.ownerValues(catanBggId);
		expect(owner.minAge ?? null).toBeNull();
		expect(owner.maxAge).toBe(14);
		await expect(gamePage.yoursCell('age')).toHaveText(addYoursText);
		await expect(gamePage.ageChip).toBeHidden();
	});
});
