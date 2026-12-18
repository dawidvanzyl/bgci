import { bggGame, readBggGames } from '../../fixtures/bggGames';
import { expect, test } from '../../fixtures/base';
import { storedGame } from '../../fixtures/storedGames';
import { CollectionPage, listFields } from '../../pages/CollectionPage';

test.describe('Standard data set — mock BGG serves the games the data set defines', { tag: ['@72IT20'] }, () => {
	test('S1 — a base game search result and details match its data-set entry', async ({ page, request }) => {
		const azul = bggGame(230802);
		expect(azul.expansionOf).toBeUndefined();
		const collection = new CollectionPage(page);
		await collection.goto();

		await collection.searchBgg(azul.name);
		const result = collection.resultRow(azul.name);
		await expect(result).toHaveCount(1);
		await expect(result).toContainText(String(azul.year));

		await collection.addResultButton(azul.name).click();

		const { gamePage } = collection;
		await expect(gamePage.heading).toHaveText(azul.name);
		await expect(gamePage.bggCell('rating')).toContainText(azul.rating.toFixed(1));
		await expect(gamePage.bggCell('weight')).toContainText(azul.weight.toFixed(2));
		await expect(gamePage.bggNote('players')).toHaveText(`The box says ${azul.minPlayers}–${azul.maxPlayers}`);
		await expect(gamePage.line).toContainText(`${azul.playTime} min`);

		expect(await storedGame(request, azul.name)).toMatchObject({
			minAge: azul.minAge,
			description: azul.description,
			minPlayTimeMinutes: azul.minPlayTime,
			maxPlayTimeMinutes: azul.maxPlayTime,
			...Object.fromEntries(listFields.map((field) => [field, azul[field]])),
		});

		await collection.backToShelf();
		const card = collection.card(azul.name);
		await expect(card).toContainText(String(azul.year));
		await expect(collection.ratingBadge(azul.name)).toContainText(azul.rating.toFixed(1));
	});

	test('S2 — an expansion that its data-set entry lists joins its parent game from Find', async ({ page }) => {
		const parent = bggGame(13);
		const expansion = bggGame(325);
		expect(expansion.expansionOf).toBe(parent.id);
		expect(parent.expansions.map((entry) => entry.id)).toContain(expansion.id);
		expect(parent.expansions).toHaveLength(3);
		const listed = parent.expansions[0];
		const collection = new CollectionPage(page);
		await collection.goto();

		await collection.importFromBgg(parent.name, parent.name);

		await expect(collection.gamePage.knownRows).toHaveCount(0);
		await collection.backToShelf();
		await collection.addKnownBggExpansion(listed.name);

		await expect(collection.ownedExpansion(listed.name)).toBeVisible();
		await collection.backToShelf();
		await expect(collection.card(listed.name)).toHaveCount(0);
	});

	test('S3 — mock BGG serves every data-set entry under its real id, and nothing else', async ({ mockBgg }) => {
		const games = readBggGames();
		expect(games.length).toBeGreaterThan(0);
		expect(new Set(games.map((game) => game.id)).size).toBe(games.length);

		for (const game of games) {
			const things = await mockBgg.thing(game.id);
			expect(things, `thing ${game.id}`).toHaveLength(1);
			expect(things[0], `thing ${game.id}`).toEqual({
				id: game.id,
				name: game.name,
				year: game.year,
				minPlayers: game.minPlayers,
				maxPlayers: game.maxPlayers,
				playTime: game.playTime,
				minPlayTime: game.minPlayTime,
				maxPlayTime: game.maxPlayTime,
				minAge: game.minAge,
				rating: game.rating,
				weight: game.weight,
			});
		}

		// The search finds expansions too, as BGG does. The API leaves out those whose base game is not on the shelf.
		for (const game of games) {
			const found = await mockBgg.search(game.name);
			expect(found, `search ${game.name}`).toContainEqual({ id: game.id, name: game.name });
		}
	});

	test('S4 — a game that is not in the data set is not served', async ({ page, mockBgg }) => {
		const games = readBggGames();
		const term = 'zzqx';
		const unknownId = Math.max(...games.map((game) => game.id)) + 1;
		expect(games.some((game) => game.name.toLowerCase().includes(term))).toBe(false);
		expect(games.some((game) => game.id === unknownId)).toBe(false);
		const collection = new CollectionPage(page);
		await collection.goto();

		await collection.searchBgg(term);

		await expect(collection.noMatch).toHaveText(`No BGG game matches “${term}”.`);
		expect(await mockBgg.thing(unknownId)).toEqual([]);
	});
});
