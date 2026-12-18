import type { APIRequestContext } from '@playwright/test';
import { expect } from './expect';
import type { GamePage } from '../pages/GamePage';
import type { JobsDashboardPage } from '../pages/JobsDashboardPage';
import { catanBggId, waitForBggStatus } from './bggSeeds';
import { runRefresh } from './bggRefresh';
import type { BggOwnerValues, MockBgg } from './mockBgg';
import { addFromBggByApi } from './shelfSeeds';

/** The owner values of the Yours scenarios: a rating of 8.5, a weight vote of 2, best player count 4 and an age of 10. */
export const catanOwnerValues: BggOwnerValues = {
	rating: 8.5,
	weightVote: 2,
	playerCountVotes: { '4': 'best' },
	minAge: 10,
};

/** The four Yours cells of `catanOwnerValues`, as the game page shows them. */
export const catanYoursTexts = {
	rating: '8.5',
	weight: '2 · Journeyman',
	players: 'Best with 4',
	age: '10 and up',
} as const;

/** The one line of a game where the owner has none of the four values. */
export const noYoursText = 'You have not rated or voted on this game yet.';

/**
 * Sets the owner values of Catan when given, adds Catan through the API and waits until it is sent and the import job
 * of the add has succeeded. Returns the game id.
 */
export async function addCatanAndImport(
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage,
	owner?: BggOwnerValues
): Promise<string> {
	if (owner) {
		await mockBgg.setOwnerValues(catanBggId, owner);
	}
	const id = await addFromBggByApi(request, catanBggId);
	await waitForBggStatus(request, 'Catan', 'sent');
	await dashboard.waitUntilSucceeded('BGG owner import');
	return id;
}

/**
 * Adds Catan with no owner values, sets the owner values, and runs the refresh. Catan has never been refreshed, so
 * the refresh selects it and the owner import joins that run. Returns the game id.
 */
export async function importByRefresh(
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage,
	owner: BggOwnerValues
): Promise<string> {
	const id = await addCatanAndImport(request, mockBgg, dashboard);
	await mockBgg.setOwnerValues(catanBggId, owner);
	await runRefresh(dashboard);
	return id;
}

/** Expects the four Yours cells of `catanOwnerValues`. */
export async function expectCatanYours(gamePage: GamePage): Promise<void> {
	await expect(gamePage.yoursCell('rating')).toHaveText(catanYoursTexts.rating);
	await expect(gamePage.yoursCell('weight')).toHaveText(catanYoursTexts.weight);
	await expect(gamePage.yoursCell('players')).toHaveText(catanYoursTexts.players);
	await expect(gamePage.yoursCell('age')).toHaveText(catanYoursTexts.age);
}
