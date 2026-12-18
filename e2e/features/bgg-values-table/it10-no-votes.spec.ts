import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { addCatanWithValues, fullBggValues } from '../../fixtures/bggValues';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

const noVotes = { ...fullBggValues, bestPlayerCounts: [], communityAge: null };

async function expectNoVotesCells(page: Page): Promise<void> {
	const gamePage = new GamePage(page);
	await expect(gamePage.bggCell('players')).toContainText('No BGG votes yet');
	await expect(gamePage.bggNote('players')).toHaveText('The box says 2–7');
	await expect(gamePage.bggCell('age')).toContainText('No BGG votes yet');
	await expect(gamePage.bggNote('age')).toHaveText('The box says 10+');
	await expect(gamePage.bggCell('players')).not.toContainText('Best with');
	await expect(gamePage.bggCell('age')).not.toContainText('and up');
}

test.describe('BGG table — a poll with no votes reads No BGG votes yet', { tag: ['@75IT10'] }, () => {
	test('S1 — both polls without votes', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg, noVotes);

		await new GamePage(page).goto(id);

		await expectNoVotesCells(page);
	});

	test('S2 — one poll with votes, one without', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg, { ...noVotes, bestPlayerCounts: ['3'] });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.bggCell('players')).toContainText('Best with 3');
		await expect(gamePage.bggNote('players')).toHaveText('The box says 2–7');
		await expect(gamePage.bggCell('age')).toContainText('No BGG votes yet');
		await expect(gamePage.bggNote('age')).toHaveText('The box says 10+');
	});

	test('S3 — phone: the no-votes state with its notes', async ({ page, request, mockBgg }) => {
		const id = await addCatanWithValues(request, mockBgg, noVotes);
		await page.setViewportSize(phoneViewport);

		await new GamePage(page).goto(id);

		await expectNoVotesCells(page);
	});
});
