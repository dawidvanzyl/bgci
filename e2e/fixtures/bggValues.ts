import type { APIRequestContext, Locator } from '@playwright/test';
import { catanBggId } from './bggSeeds';
import type { BggGameMetrics, MockBgg } from './mockBgg';
import { addFromBggByApi } from './shelfSeeds';

/** The full set of BGG values of the BGG table scenarios. */
export const fullBggValues: BggGameMetrics = {
	rating: 7.7,
	ratingCount: 108000,
	weight: 2.32,
	minPlayers: 2,
	maxPlayers: 7,
	minAge: 10,
	bestPlayerCounts: ['4', '5'],
	communityAge: 8,
	year: 2010,
	playTime: 30,
};

/** Sets the values of Catan at mock BGG, adds it through the API and returns the game id. */
export async function addCatanWithValues(
	request: APIRequestContext,
	mockBgg: MockBgg,
	values: BggGameMetrics = fullBggValues
): Promise<string> {
	await mockBgg.setGameMetrics(catanBggId, values);
	return addFromBggByApi(request, catanBggId);
}

export interface Box {
	x: number;
	y: number;
	width: number;
	height: number;
}

/** The bounding box of a visible element. The caller has waited until the element is visible. */
export async function boxOf(locator: Locator): Promise<Box> {
	const box = await locator.boundingBox();
	if (!box) {
		throw new Error('The element has no bounding box');
	}
	return box;
}

/** The tolerance, in pixels, for edges that must be equal. */
export const edgeTolerance = 1;
