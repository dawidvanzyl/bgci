import { expect, test } from '../../fixtures/base';
import { addCatanFromBgg, handGameName } from '../../fixtures/bggSeeds';
import { CollectionPage, type ViewMode } from '../../pages/CollectionPage';

const badgeTextByView: [ViewMode, string][] = [
	['Large icons', '★ 7.5'],
	['Medium icons', '★ 7.5'],
	['Small icons', '7.5'],
	['List', '★ 7.5'],
	['Details', '★ 7.5'],
];

async function addHandGame(collection: CollectionPage): Promise<void> {
	await collection.goto();
	await collection.addGame({ name: handGameName, rating: '7.5' });
}

test.describe('Rating count — a game added by hand shows no count and no hero line', { tag: ['@74IT12'] }, () => {
	test("S1 — a hand game's rating badge has no count in any view", async ({ page }) => {
		const collection = new CollectionPage(page);
		await addHandGame(collection);

		await collection.reload();

		const badge = collection.ratingBadge(handGameName);
		for (const [view, text] of badgeTextByView) {
			await test.step(view, async () => {
				await collection.setView(view);
				await expect(badge).toHaveText(text);
				await expect(badge).not.toHaveAttribute('title');
			});
		}
	});

	test('S2 — the dialog of a hand game has no hero line', async ({ page }) => {
		const collection = new CollectionPage(page);
		await addHandGame(collection);

		await collection.openEdit(handGameName);

		await expect(collection.formField('name')).toHaveValue(handGameName);
		await expect(collection.infoHeroUpdated).toBeHidden();
		await expect(collection.dialog).not.toContainText('ratings', { useInnerText: true });
		await expect(collection.dialog).not.toContainText('Updated from BGG', { useInnerText: true });
	});

	test('S3 — a BGG game beside it still shows its count (control)', async ({ page }) => {
		const collection = new CollectionPage(page);
		await addHandGame(collection);
		await addCatanFromBgg(collection);

		await collection.reload();
		await collection.setView('List');

		await expect(collection.ratingBadge('Catan')).toHaveText('★ 7.1 · 52.9k');
		await expect(collection.ratingBadge(handGameName)).toHaveText('★ 7.5');
	});
});
