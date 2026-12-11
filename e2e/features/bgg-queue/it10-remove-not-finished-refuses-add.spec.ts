import { expect, test } from '../../fixtures/base';
import { catanBggId, isAddOf, isRemoveOf } from '../../fixtures/bggSeeds';
import {
	catanRefusal,
	releaseAndWaitForRemove,
	seedHeldRemove,
	waitUntilNoAddJob,
} from '../../fixtures/removeNotFinished';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Remove not finished — user adds a game whose BGG remove is not finished', { tag: ['@86IT10'] }, () => {
	test('S1 — a held remove refuses the add, and no add follows the release', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const collection = new CollectionPage(page);
		const collId = await seedHeldRemove(collection, request, mockBgg);

		await collection.tryImportFromBgg('catan', 'Catan');
		const callout = collection.refusal;
		const row = collection.resultRow('Catan');
		await expect(callout).toBeVisible();

		await expect(callout).toHaveText(catanRefusal);
		await expect(row).toBeVisible();
		const calloutBox = await collection.box(callout);
		const rowBox = await collection.box(row);
		expect(calloutBox.bottom).toBeLessThanOrEqual(rowBox.top);
		await expect(callout.getByRole('button')).toHaveCount(0);
		await expect(collection.addResultButton('Catan')).toHaveText('Add');
		await expect(collection.addResultButton('Catan')).toBeEnabled();
		await expect(page).toHaveURL(/#\/find$/);

		await collection.reload();
		await collection.openShelf();
		await expect(collection.card('Catan')).toHaveCount(0);

		await releaseAndWaitForRemove(mockBgg, collId);
		await waitUntilNoAddJob(jobsDashboard);
		const adds = await mockBgg.attempts('add', isAddOf(catanBggId));
		expect(adds).toHaveLength(1);
		const removes = await mockBgg.attempts('remove', isRemoveOf(collId));
		expect(adds[0].startedAt).toBeLessThan(removes[0].startedAt);
	});

	test('S2 — the refusal stays until the owner searches again', async ({ page, request, mockBgg }) => {
		const collection = new CollectionPage(page);
		await seedHeldRemove(collection, request, mockBgg);

		await collection.tryImportFromBgg('catan', 'Catan');
		await expect(collection.refusal).toBeVisible();
		const shownAt = Date.now();

		await expect.poll(() => Date.now() - shownAt, { intervals: [250], timeout: 8000 }).toBeGreaterThanOrEqual(6000);
		await expect(collection.refusal).toBeVisible();

		await collection.searchBgg('catan');

		await expect(collection.refusal).toBeHidden();
		await expect(collection.addResultButton('Catan')).toBeVisible();
	});

	test('S3 — control: once the remove is finished, the same add is accepted', async ({ page, request, mockBgg }) => {
		const collection = new CollectionPage(page);
		const collId = await seedHeldRemove(collection, request, mockBgg);
		await releaseAndWaitForRemove(mockBgg, collId);

		await collection.importFromBgg('catan', 'Catan');

		await expect(collection.gamePage.heading).toHaveText('Catan');
		await collection.backToShelf();
		await expect(collection.card('Catan')).toBeVisible();
		await expect(collection.coverFlag('Catan')).toBeVisible();
	});
});
