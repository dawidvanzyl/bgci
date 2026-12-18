import { expect, test } from '../../fixtures/base';
import { boxOf } from '../../fixtures/bggValues';
import { addCatanAndImport, noYoursText } from '../../fixtures/ownerValues';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';
import type { BggOwnerValues } from '../../fixtures/mockBgg';

async function expectOneLine(gamePage: GamePage): Promise<void> {
	await expect(gamePage.yoursSection.getByRole('heading', { name: 'Yours' })).toBeVisible();
	await expect(gamePage.yoursEmpty).toHaveText(noYoursText);
	await expect(gamePage.yoursTable).toHaveCount(0);
	await expect(gamePage.yoursSection.getByRole('cell')).toHaveCount(0);
	await expect(gamePage.bggTable).toBeVisible();
	const bgg = await boxOf(gamePage.bggTable);
	const yours = await boxOf(gamePage.yoursSection);
	expect(yours.y).toBeGreaterThanOrEqual(bgg.y + bgg.height);
}

test.describe('Yours — none of the four values gives one line', { tag: ['@75IT51'] }, () => {
	test('S1 — desktop: no values', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText('Catan');
		await expectOneLine(gamePage);
	});

	test('S2 — phone: no values', async ({ page, request, mockBgg, jobsDashboard }) => {
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard);
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText('Catan');
		await expectOneLine(gamePage);
	});

	test('S3 — a maximum age and a Recommended answer count as no values', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const owner: BggOwnerValues = { maxAge: 14, playerCountVotes: { '5': 'recommended' } };
		const id = await addCatanAndImport(request, mockBgg, jobsDashboard, owner);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText('Catan');
		await expectOneLine(gamePage);
	});
});
