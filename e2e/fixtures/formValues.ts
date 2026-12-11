import type { APIRequestContext } from '@playwright/test';
import { expect } from './base';
import { storedGame } from './storedGames';
import { listFields, type CollectionPage } from '../pages/CollectionPage';
import { editFields, type EditField } from '../pages/GamePage';

/** The values that the edit sheet has no field for. */
type StoredField =
	| 'rating'
	| 'bestPlayersMin'
	| 'bestPlayersMax'
	| 'minPlayTime'
	| 'maxPlayTime'
	| 'minAge'
	| 'cover'
	| 'description'
	| (typeof listFields)[number];

const storedKeys = {
	rating: 'bggRating',
	bestPlayersMin: 'bestPlayerCountMin',
	bestPlayersMax: 'bestPlayerCountMax',
	minPlayTime: 'minPlayTimeMinutes',
	maxPlayTime: 'maxPlayTimeMinutes',
	minAge: 'minAge',
	cover: 'coverImageUrl',
	description: 'description',
	categories: 'categories',
	mechanics: 'mechanics',
	designers: 'designers',
	artists: 'artists',
	publishers: 'publishers',
	subdomains: 'subdomains',
} as const satisfies Record<StoredField, string>;

const isEditField = (field: string): field is EditField => (editFields as string[]).includes(field);

/**
 * Asserts each given value of a game added by hand. The fields of the edit sheet are read on the sheet, and the page
 * ends on the Shelf. The sheet has no other field, so every other value is read from the stored game.
 */
export async function expectEditFormValues(
	collection: CollectionPage,
	request: APIRequestContext,
	name: string,
	expected: Partial<Record<EditField | StoredField, string>>
): Promise<void> {
	const { gamePage } = collection;
	const stored = await storedGame(request, name);
	await collection.openEdit(name);
	for (const [field, value] of Object.entries(expected) as [EditField | StoredField, string][]) {
		const what = `${name}: ${field}`;
		if (isEditField(field)) {
			await expect(gamePage.editField(field), what).toHaveValue(value);
		} else if ((listFields as readonly string[]).includes(field)) {
			expect((stored[storedKeys[field]] as string[]).join(', '), what).toBe(value);
		} else {
			expect(String(stored[storedKeys[field]] ?? ''), what).toBe(value);
		}
	}
	await gamePage.cancelEdit();
	await collection.backToShelf();
}
