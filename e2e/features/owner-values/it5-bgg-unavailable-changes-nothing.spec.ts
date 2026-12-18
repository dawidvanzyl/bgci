import { expect, test } from '../../fixtures/base';
import { catanBggId } from '../../fixtures/bggSeeds';
import { runStoppedRefresh, stoppedRefreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { addCatanAndImport, catanOwnerValues, catanYoursTexts, expectCatanYours } from '../../fixtures/ownerValues';
import { GamePage } from '../../pages/GamePage';

test.describe('Yours — BGG unavailable changes nothing', { tag: ['@75IT5'] }, () => {
	test('S1 — BGG unavailable during the refresh', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, catanOwnerValues);
		await mockBgg.setOwnerValues(catanBggId, { rating: 6 });
		await mockBgg.setAvailable(false);
		await runStoppedRefresh(jobsDashboard);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expectCatanYours(gamePage);
		await expect(gamePage.heading).toHaveText('Catan');
		await expect(page.getByTestId('state-error')).toHaveCount(0);
		await expect(gamePage.goneState).toBeHidden();
		const shown = (await gamePage.yoursSection.textContent()) ?? '';
		// The rating control adds its own texts: the Change control, + Add yours and the Pending chip.
		const controlTexts = ['Change', 'Add yours', 'Pending'];
		const rest = [
			'Yours',
			'Rating',
			'Weight',
			'Player count',
			'Age',
			...Object.values(catanYoursTexts),
			...controlTexts,
		].reduce((text, known) => text.replace(known, ''), shown);
		expect(rest.trim()).toBe('');
	});
});
