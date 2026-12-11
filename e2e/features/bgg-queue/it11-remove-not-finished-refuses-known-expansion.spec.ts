import { expect, test } from '../../fixtures/base';
import { catanSeafarersName, openCatanExpansions, seafarersBggId } from '../../fixtures/bggSeeds';
import { seafarersRefusal, seedHeldExpansionRemove } from '../../fixtures/removeNotFinished';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe(
	'Remove not finished — user adds a BGG expansion whose BGG remove is not finished',
	{ tag: ['@86IT11'] },
	() => {
		test('S1 — refused from the Find search', async ({ page, request, mockBgg }) => {
			const collection = new CollectionPage(page);
			await seedHeldExpansionRemove(collection, request, mockBgg);
			await expect(collection.ownedExpansion(catanSeafarersName)).toHaveCount(0);

			await collection.tryAddKnownBggExpansion(catanSeafarersName);
			const warning = collection.refusal;
			const row = collection.resultRow(catanSeafarersName);
			await expect(warning).toBeVisible();

			await expect(warning).toHaveAttribute('role', 'alert');
			await expect(warning).toHaveText(seafarersRefusal);
			const warningBox = await collection.box(warning);
			const rowBox = await collection.box(row);
			expect(warningBox.bottom).toBeLessThanOrEqual(rowBox.top);
			await expect(collection.addResultButton(catanSeafarersName)).toHaveText('Add Expansion');

			await collection.reload();
			await collection.openShelf();
			await openCatanExpansions(collection);
			await expect(collection.ownedExpansion(catanSeafarersName)).toHaveCount(0);
			expect(await mockBgg.attempts('add', (attempt) => attempt.bggId === seafarersBggId)).toHaveLength(1);
		});
	}
);
