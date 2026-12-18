import { expect, test } from '../../fixtures/base';
import { boxOf, edgeTolerance, fullBggValues } from '../../fixtures/bggValues';
import { catanBggId } from '../../fixtures/bggSeeds';
import { addCatanAndImport, catanOwnerValues } from '../../fixtures/ownerValues';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

const headings = ['Rating', 'Weight', 'Player count', 'Age'];

test.describe('Yours — two separate tables with the same columns', { tag: ['@75IT12'] }, () => {
	test('S1 — desktop: two tables, same columns, Yours under BGG', async ({ page, request, mockBgg, jobsDashboard }) => {
		await mockBgg.setGameMetrics(catanBggId, fullBggValues);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, catanOwnerValues);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.bggTable.getByRole('heading', { name: 'BGG' })).toBeVisible();
		await expect(gamePage.yoursSection.getByRole('heading', { name: 'Yours' })).toBeVisible();
		await expect(gamePage.bggHeadings).toHaveText(headings);
		await expect(gamePage.yoursHeadings).toHaveText(headings);
		const bgg = await boxOf(gamePage.bggTable);
		const yours = await boxOf(gamePage.yoursSection);
		expect(yours.y).toBeGreaterThanOrEqual(bgg.y + bgg.height);
		const tops = [
			(await boxOf(gamePage.yoursCell('rating'))).y,
			(await boxOf(gamePage.yoursCell('weight'))).y,
			(await boxOf(gamePage.yoursCell('players'))).y,
			(await boxOf(gamePage.yoursCell('age'))).y,
		];
		expect(Math.max(...tops) - Math.min(...tops)).toBeLessThanOrEqual(edgeTolerance);
	});

	test('S2 — phone: two tables of two rows of two', async ({ page, request, mockBgg, jobsDashboard }) => {
		await mockBgg.setGameMetrics(catanBggId, fullBggValues);
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, catanOwnerValues);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.bggTable.getByRole('heading', { name: 'BGG' })).toBeVisible();
		await expect(gamePage.yoursSection.getByRole('heading', { name: 'Yours' })).toBeVisible();
		await expect(gamePage.yoursHeadings).toHaveText(headings);
		await expect(gamePage.bggHeadings).toHaveText(headings);
		const bgg = await boxOf(gamePage.bggTable);
		const yours = await boxOf(gamePage.yoursSection);
		expect(yours.y).toBeGreaterThanOrEqual(bgg.y + bgg.height);
		const rating = await boxOf(gamePage.yoursCell('rating'));
		const weight = await boxOf(gamePage.yoursCell('weight'));
		const players = await boxOf(gamePage.yoursCell('players'));
		const age = await boxOf(gamePage.yoursCell('age'));
		expect(Math.abs(rating.y - weight.y)).toBeLessThanOrEqual(edgeTolerance);
		expect(rating.x).toBeLessThan(weight.x);
		expect(Math.abs(players.y - age.y)).toBeLessThanOrEqual(edgeTolerance);
		expect(players.y).toBeGreaterThan(rating.y + rating.height);
	});
});
