import { expect, test } from '../../fixtures/base';
import { acceptedWriteLabels, addCatanFromBgg, catanBggId, jobTimeoutMs } from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Queue BGG writes — a successful add clears the Pending mark', { tag: ['@86IT5'] }, () => {
	test('S1 — the mark clears after the job succeeds', async ({ page, mockBgg }) => {
		const collection = new CollectionPage(page);
		await collection.goto();

		await addCatanFromBgg(collection);
		await expect
			.poll(async () => (await acceptedWriteLabels(mockBgg)).includes(`add:${catanBggId}`), { timeout: jobTimeoutMs })
			.toBe(true);
		await collection.reloadUntil(
			async () => (await collection.card('Catan').count()) === 1 && (await collection.coverFlag('Catan').count()) === 0,
			'Catan shows its card with no cover flag'
		);

		await expect(collection.card('Catan')).toBeVisible();
		await expect(collection.coverFlag('Catan')).toHaveCount(0);
		await expect(collection.cardLink('Catan')).toHaveAccessibleName('Catan');
	});
});
