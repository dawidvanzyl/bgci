import { expect, test } from '../../fixtures/base';
import { catanSeafarersName, openCatanExpansions, seafarersBggId } from '../../fixtures/bggSeeds';
import { seafarersRefusal, seedHeldExpansionRemove } from '../../fixtures/removeNotFinished';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe(
	'Remove not finished — user adds a Known BGG expansion whose BGG remove is not finished',
	{ tag: ['@86IT11'] },
	() => {
		test('S1 — refused from Known BGG expansions', async ({ page, request, mockBgg }) => {
			const collection = new CollectionPage(page);
			await seedHeldExpansionRemove(collection, request, mockBgg);
			const { gamePage } = collection;
			const addButton = gamePage.addExpansionButton(catanSeafarersName);
			await expect(addButton).toBeVisible();
			await expect(collection.ownedExpansion(catanSeafarersName)).toHaveCount(0);

			await collection.tryAddKnownBggExpansion(catanSeafarersName);
			const warning = gamePage.expansionsPanel.getByTestId('expansions-error');
			await expect(warning).toBeVisible();

			await expect(warning).toHaveAttribute('role', 'alert');
			await expect(warning).toHaveText(seafarersRefusal);
			const warningBox = await collection.box(warning);
			const rowBox = await collection.box(gamePage.knownRows.first());
			expect(warningBox.bottom).toBeLessThanOrEqual(rowBox.top);
			await expect(addButton).toHaveText('Add');
			await expect(collection.ownedExpansion(catanSeafarersName)).toHaveCount(0);

			await collection.backToShelf();
			await collection.reload();
			await openCatanExpansions(collection);
			await expect(addButton).toBeVisible();
			await expect(collection.ownedExpansion(catanSeafarersName)).toHaveCount(0);
			expect(await mockBgg.attempts('add', (attempt) => attempt.bggId === seafarersBggId)).toHaveLength(1);
		});
	}
);
