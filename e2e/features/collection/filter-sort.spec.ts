import { expect, test } from '../../fixtures/base';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Filter — user filters the collection by name', { tag: ['@61IT11'] }, () => {
	test('S1 — filter by part of a name', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: 'Volcano Run', categories: 'Plain' });
		await collection.addGame({ name: 'Glacier Hop', categories: 'Plain' });
		await collection.addGame({ name: 'Volcano Rescue', categories: 'Plain' });
		await collection.reload();

		await collection.filter('volcano');

		await expect(collection.cards).toHaveCount(2);
		await expect(collection.card('Volcano Run')).toBeVisible();
		await expect(collection.card('Volcano Rescue')).toBeVisible();
		await expect(collection.card('Glacier Hop')).toHaveCount(0);

		await collection.clearFilter();
		await expect(collection.cards).toHaveCount(3);
	});
});

test.describe('Filter — a filter that matches nothing', { tag: ['@61IT16'] }, () => {
	test('S1 — a filter that matches nothing', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: 'Red Box', categories: 'Farming' });
		await collection.addGame({ name: 'Blue Box', categories: 'Space' });
		await collection.reload();

		await collection.filter('underwater');

		await expect(collection.cards).toHaveCount(0);
		await expect(collection.noMatchState).toContainText('Nothing on the shelf matches');

		await collection.clearFilter();
		await expect(collection.card('Red Box')).toBeVisible();
		await expect(collection.card('Blue Box')).toBeVisible();
	});
});
