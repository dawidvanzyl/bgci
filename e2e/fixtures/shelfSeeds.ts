import type { APIRequestContext, APIResponse } from '@playwright/test';
import { expect } from './expect';
import {
	catanBggId,
	citiesAndKnightsBggId,
	isAddOf,
	tradersAndBarbariansBggId,
	waitForBggStatus,
	waitUntilWriteHeld,
} from './bggSeeds';
import type { MockBgg } from './mockBgg';
import type { JobsDashboardPage } from '../pages/JobsDashboardPage';

export interface HandGame {
	name: string;
	parentGameId?: string;
	bggWeight?: number;
	minPlayers?: number;
	maxPlayers?: number;
	playTimeMinutes?: number;
	bggRating?: number;
	categories?: string[];
	mechanics?: string[];
	designers?: string[];
	artists?: string[];
	publishers?: string[];
	subdomains?: string[];
}

export const phoneViewport = { width: 375, height: 812 };

async function expectOk(response: APIResponse, step: string): Promise<void> {
	expect(response.ok(), `${step} answered ${response.status()}`).toBe(true);
}

/** Adds a game by hand through the API and returns its id. */
export async function addByHand(request: APIRequestContext, game: HandGame): Promise<string> {
	const response = await request.post('/api/games', { data: game });
	await expectOk(response, `Adding "${game.name}" by hand`);
	return (await response.json()) as string;
}

/** Adds the BGG game through the API, as the app does, and returns its id. The BGG write is queued. */
export async function addFromBggByApi(
	request: APIRequestContext,
	bggId: number,
	parentGameId?: string
): Promise<string> {
	const preview = await request.get(`/api/bgg/game/${bggId}/preview`);
	await expectOk(preview, `The preview of BGG game ${bggId}`);
	const response = await request.post('/api/games/from-bgg', {
		data: { ...((await preview.json()) as Record<string, unknown>), parentGameId },
	});
	await expectOk(response, `Adding BGG game ${bggId}`);
	return ((await response.json()) as { id: string }).id;
}

/** Removes a game that was added by hand, so no BGG remove is queued. */
export async function removeByApi(request: APIRequestContext, id: string): Promise<void> {
	await expectOk(await request.delete(`/api/games/${id}`), `Removing game ${id}`);
}

export interface CatanFamily {
	catan: string;
	/** The add of this expansion failed. */
	citiesAndKnights: string;
	/** Added by hand. */
	houseRules: string;
	/** The add of this expansion is held at mock BGG, so it stays pending. */
	traders: string;
}

/**
 * Catan (sent) with three expansions: one failed, one added by hand and one pending. The write of the pending one is
 * held, so the spec releases it and ends within 20 seconds of this seed.
 */
export async function seedCatanFamily(
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<CatanFamily> {
	const catan = await addFromBggByApi(request, catanBggId);
	await waitForBggStatus(request, 'Catan', 'sent');
	await mockBgg.failNextWrites(3);
	const citiesAndKnights = await addFromBggByApi(request, citiesAndKnightsBggId, catan);
	await waitForBggStatus(request, 'Catan: Cities & Knights', 'failed');
	await dashboard.waitUntilFailed('BGG add');
	const houseRules = await addByHand(request, { name: 'Catan: House Rules Pack', parentGameId: catan });
	await mockBgg.holdWrites('next');
	const traders = await addFromBggByApi(request, tradersAndBarbariansBggId, catan);
	await waitUntilWriteHeld(mockBgg, 'add', isAddOf(tradersAndBarbariansBggId));
	return { catan, citiesAndKnights, houseRules, traders };
}

export interface HandFamilies {
	harbourLights: string;
	stormSeason: string;
	nightMarket: string;
	lanternRoad: string;
	ferryCrossing: string;
	quietMeadow: string;
}

type GameValues = Omit<HandGame, 'name' | 'parentGameId'>;

/** Two base games with expansions and one without, all added by hand. */
export async function seedHandFamilies(
	request: APIRequestContext,
	values: { quietMeadow?: GameValues; ferryCrossing?: GameValues } = {}
): Promise<HandFamilies> {
	const harbourLights = await addByHand(request, { name: 'Harbour Lights' });
	const stormSeason = await addByHand(request, { name: 'Harbour Lights: Storm Season', parentGameId: harbourLights });
	const nightMarket = await addByHand(request, { name: 'Harbour Lights: Night Market', parentGameId: harbourLights });
	const lanternRoad = await addByHand(request, { name: 'Lantern Road' });
	const ferryCrossing = await addByHand(request, {
		name: 'Lantern Road: Ferry Crossing',
		parentGameId: lanternRoad,
		...values.ferryCrossing,
	});
	const quietMeadow = await addByHand(request, { name: 'Quiet Meadow', ...values.quietMeadow });
	return { harbourLights, stormSeason, nightMarket, lanternRoad, ferryCrossing, quietMeadow };
}

/** The hand families and one expansion whose base game was removed from the collection. */
export async function seedFamiliesWithOrphan(request: APIRequestContext): Promise<HandFamilies & { tinMines: string }> {
	const families = await seedHandFamilies(request);
	const copperCoast = await addByHand(request, { name: 'Copper Coast' });
	const tinMines = await addByHand(request, { name: 'Copper Coast: Tin Mines', parentGameId: copperCoast });
	await removeByApi(request, copperCoast);
	return { ...families, tinMines };
}
