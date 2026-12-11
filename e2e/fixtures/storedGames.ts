import type { APIRequestContext } from '@playwright/test';

/** A game as `GET /api/games` lists it. It proves what is stored where the game page shows no such value. */
export interface StoredGame {
	id: string;
	name: string;
	description: string | null;
	minPlayTimeMinutes: number | null;
	maxPlayTimeMinutes: number | null;
	bggRating: number | null;
	minAge: number | null;
	bestPlayerCountMin: number | null;
	bestPlayerCountMax: number | null;
	coverImageUrl: string | null;
	categories: string[];
	mechanics: string[];
	designers: string[];
	artists: string[];
	publishers: string[];
	subdomains: string[];
}

export async function storedGame(request: APIRequestContext, name: string): Promise<StoredGame> {
	const games = (await (await request.get('/api/games')).json()) as StoredGame[];
	const game = games.find((entry) => entry.name === name);
	if (!game) {
		throw new Error(`The API lists no game "${name}"`);
	}
	return game;
}
