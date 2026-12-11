import { expect, test } from '../../fixtures/base';
import { waitForBggStatus } from '../../fixtures/bggSeeds';
import { phoneViewport, seedCatanFamily } from '../../fixtures/shelfSeeds';
import { ShelfPage } from '../../pages/ShelfPage';

test.describe('Shelf — a base game shows its expansions and their write status', { tag: ['@162IT7'] }, () => {
	test('S1 — strip count, dots and rollup in Covers', async ({ page, request, mockBgg, jobsDashboard }) => {
		const family = await seedCatanFamily(request, mockBgg, jobsDashboard);
		const shelf = new ShelfPage(page);

		await shelf.goto();

		await expect(shelf.coversButton).toHaveAttribute('aria-pressed', 'true');
		await expect(shelf.card(family.catan).getByText('Base game', { exact: true })).toBeVisible();
		await expect(shelf.expansionCount(family.catan)).toHaveText('3 expansions');
		await expect(shelf.miniDot(family.citiesAndKnights)).toHaveAttribute('data-status', 'failed');
		await expect(shelf.miniDot(family.citiesAndKnights)).toBeVisible();
		await expect(shelf.miniDot(family.traders)).toHaveAttribute('data-status', 'pending');
		await expect(shelf.miniDot(family.traders)).toBeVisible();
		await expect(shelf.expansionRollup(family.catan)).toHaveText('1 failed · 1 pending');
		await expect(shelf.count).toHaveText('1 base game · 3 expansions');
		await mockBgg.releaseWrites();
	});

	test('S2 — the rollup follows the stored status after a reload', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		const family = await seedCatanFamily(request, mockBgg, jobsDashboard);
		const shelf = new ShelfPage(page);
		await shelf.goto();

		await shelf.reload();

		await expect(shelf.expansionCount(family.catan)).toHaveText('3 expansions');
		await expect(shelf.expansionRollup(family.catan)).toHaveText('1 failed · 1 pending');
		await mockBgg.releaseWrites();
	});

	test('S3 — the rollup changes when the pending write succeeds', async ({ page, request, mockBgg, jobsDashboard }) => {
		const family = await seedCatanFamily(request, mockBgg, jobsDashboard);
		const shelf = new ShelfPage(page);
		await shelf.goto();
		await expect(shelf.expansionRollup(family.catan)).toHaveText('1 failed · 1 pending');

		await mockBgg.releaseWrites();
		await waitForBggStatus(request, 'Catan: Traders & Barbarians', 'sent');
		await shelf.reload();

		await expect(shelf.expansionRollup(family.catan)).toHaveText('1 failed');
		await expect(shelf.expansionCount(family.catan)).toHaveText('3 expansions');
		await expect(shelf.miniDot(family.citiesAndKnights)).toHaveAttribute('data-status', 'failed');
		await expect(shelf.miniDot(family.traders)).toHaveCount(0);
		await expect(shelf.miniDot(family.houseRules)).toHaveCount(0);
	});

	test('S4 — phone: expansion button and status dots', async ({ page, request, mockBgg, jobsDashboard }) => {
		await page.setViewportSize(phoneViewport);
		const family = await seedCatanFamily(request, mockBgg, jobsDashboard);
		const shelf = new ShelfPage(page);

		await shelf.goto();

		const button = shelf.familyToggle(family.catan);
		await expect(button).toHaveAccessibleName('3 expansions, 2 with a problem');
		await expect(button).toHaveText('3');
		await mockBgg.releaseWrites();
	});
});
