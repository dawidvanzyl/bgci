import { expect, test } from '../../fixtures/base';
import { expectEditFormValues } from '../../fixtures/formValues';
import { expectShelfAddress } from '../../fixtures/gamePage';
import { seedHandFamilies } from '../../fixtures/shelfSeeds';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Edit game — edits persist after a reload', { tag: ['@61IT3'] }, () => {
	test('S1 — edited details persist', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: 'Draft Original', year: '2001', playTime: '30', weight: '2' });

		await collection.openEdit('Draft Original');
		await collection.gamePage.fillEdit({ name: 'Draft Revised', year: '2015', playTime: '45', weight: '3.5' });
		await collection.gamePage.saveEdit();
		await collection.reload();
		await collection.backToShelf();

		await expect(collection.card('Draft Revised')).toBeVisible();
		await expect(collection.card('Draft Original')).toHaveCount(0);
		await expectEditFormValues(collection, request, 'Draft Revised', { year: '2015', playTime: '45', weight: '3.5' });
	});

	test('S2 — editing one game does not change another', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: 'Edit Target', weight: '2' });
		await collection.addGame({ name: 'Bystander', weight: '3' });

		await collection.openEdit('Edit Target');
		await collection.gamePage.fillEdit({ weight: '4.5' });
		await collection.gamePage.saveEdit();
		await collection.reload();
		await collection.backToShelf();

		await expect(collection.cards).toHaveCount(2);
		await expectEditFormValues(collection, request, 'Edit Target', { weight: '4.5' });
		await expectEditFormValues(collection, request, 'Bystander', { weight: '3' });
	});
});

test.describe('Remove game — removals persist after a reload', { tag: ['@61IT4'] }, () => {
	test('S1 — a removed game stays removed after reload, and others remain', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: 'Keep Me Game' });
		await collection.addGame({ name: 'Remove Me Game' });

		await collection.remove('Remove Me Game');
		await expect(collection.card('Remove Me Game')).toHaveCount(0);
		await collection.reload();

		await expect(collection.card('Remove Me Game')).toHaveCount(0);
		await expect(collection.card('Keep Me Game')).toBeVisible();
	});

	test('S2 — removing the only game shows the empty state after reload', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: 'Lonely Game' });

		await collection.remove('Lonely Game');
		await expect(collection.emptyState).toContainText('Your shelf is empty');
		await collection.reload();

		await expect(collection.emptyState).toContainText('Your shelf is empty');
		await expect(collection.cards).toHaveCount(0);
	});

	test('S3 — removing a base game removes its expansions, and that persists', async ({ page, request }) => {
		const games = await seedHandFamilies(request);
		const collection = new CollectionPage(page);
		const { gamePage } = collection;
		await gamePage.goto(games.harbourLights);
		await expect(gamePage.heading).toHaveText('Harbour Lights');

		await gamePage.removeButton.click();

		await expect(gamePage.removeSheet).toContainText('Remove Harbour Lights?');
		await expect(gamePage.removeSheet).toContainText('Its 2 expansions go too. This cannot be undone.');

		await gamePage.confirmRemoveButton.click();
		await expectShelfAddress(page);
		await collection.reload();

		const listed = ((await (await request.get('/api/games')).json()) as { name: string }[]).map((game) => game.name);
		expect(listed).toContain('Lantern Road');
		for (const removed of ['Harbour Lights', 'Harbour Lights: Storm Season', 'Harbour Lights: Night Market']) {
			expect(listed).not.toContain(removed);
		}
		await expect(collection.card('Lantern Road')).toBeVisible();
	});
});
