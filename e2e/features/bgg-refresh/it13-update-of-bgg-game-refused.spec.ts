import type { APIRequestContext } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { gameIdOf, handGameName, seedSentGame } from '../../fixtures/bggSeeds';
import { refreshedRatingLine } from '../../fixtures/ratingLine';
import { CollectionPage } from '../../pages/CollectionPage';

interface ListedGame {
	id: string;
	name: string;
	bggRating: number | null;
	playTimeMinutes: number | null;
}

async function listedGames(request: APIRequestContext): Promise<ListedGame[]> {
	return (await (await request.get('/api/games')).json()) as ListedGame[];
}

/** Sends the update endpoint every field of the listed game, with the changes on top. */
async function updateGame(request: APIRequestContext, name: string, changes: Record<string, unknown>) {
	const id = await gameIdOf(request, name);
	const game = (await listedGames(request)).find((entry) => entry.id === id);
	return request.put(`/api/games/${id}`, { data: { ...game, ...changes } });
}

test.describe(
	'BGG refresh — a game from BGG cannot be changed through the update endpoint',
	{ tag: ['@74IT13'] },
	() => {
		test('S1 — the update endpoint refuses a game from BGG', async ({ page, request }) => {
			const collection = new CollectionPage(page);
			await collection.goto();
			await seedSentGame(collection, request, 'catan', 'Catan');

			const response = await updateGame(request, 'Catan', {
				name: 'Catan Edited',
				bggRating: 9.9,
				playTimeMinutes: 15,
			});

			expect(response.status()).toBe(409);
			expect(await response.json()).toEqual({ reason: 'bgg-game-read-only' });
			const games = await listedGames(request);
			expect(games.map((game) => game.name)).toEqual(['Catan']);
			expect(games[0]).toMatchObject({ bggRating: 7.1, playTimeMinutes: 90 });
			await collection.reload();
			await expect(collection.card('Catan')).toContainText('1995');
			await expect(collection.ratingBadge('Catan')).toHaveText(refreshedRatingLine('★ 7.1 · 52.9k'));
		});

		test('S2 — a game added by hand can still be updated', async ({ page, request }) => {
			const collection = new CollectionPage(page);
			await collection.goto();
			await collection.addGame({ name: handGameName, playTime: '30' });

			const response = await updateGame(request, handGameName, { playTimeMinutes: 45 });

			expect(response.status()).toBe(204);
			const games = await listedGames(request);
			expect(games.map((game) => game.name)).toEqual([handGameName]);
			expect(games[0].playTimeMinutes).toBe(45);
		});
	}
);
