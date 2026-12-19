import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { ageText, waitUntilAgeSent } from '../../fixtures/ownerAge';
import { addCatanAndImport } from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

test.describe('Age vote — saving keeps a maximum age set on the BGG website', { tag: ['@75IT57'] }, () => {
	test('S1 — a new vote keeps the maximum age', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { rating: 8.5, maxAge: 14 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.ageAdd).toBeVisible();

		await gamePage.ageAdd.click();
		await gamePage.ageSheet.waitFor();
		await gamePage.pickAge(10);
		await gamePage.saveAge();
		await waitUntilAgeSent(gamePage, jobsDashboard);

		const owner = await mockBgg.ownerValues(catanBggId);
		expect(owner.minAge).toBe(10);
		expect(owner.maxAge).toBe(14);
		const writes = await mockBgg.ageWrites(catanBggId);
		expect(writes).toHaveLength(1);
		expect(writes[0].minAge).toBe(10);
		expect(writes[0].maxAge).toBeUndefined();
		expect(writes[0].clear).toBeFalsy();
		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
		await expect(gamePage.ageChip).toBeHidden();
		await expect(gamePage.yoursTable).not.toContainText('14');
	});

	test('S2 — a changed vote keeps the maximum age', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, { minAge: 8, maxAge: 14 });
		const gamePage = new GamePage(page);
		await gamePage.goto(id);

		await gamePage.openAgeSheet();
		await gamePage.pickAge(10);
		await gamePage.saveAge();
		await waitUntilAgeSent(gamePage, jobsDashboard);

		const owner = await mockBgg.ownerValues(catanBggId);
		expect(owner.minAge).toBe(10);
		expect(owner.maxAge).toBe(14);
		await expect(gamePage.yoursCell('age')).toHaveText(ageText(10));
	});
});
