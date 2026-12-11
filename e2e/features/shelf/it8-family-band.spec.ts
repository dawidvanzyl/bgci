import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import type { MockBgg } from '../../fixtures/mockBgg';
import { phoneViewport, seedCatanFamily, type CatanFamily } from '../../fixtures/shelfSeeds';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { ShelfPage } from '../../pages/ShelfPage';

const expansionsOf = (family: CatanFamily) => [
	{ id: family.citiesAndKnights, shortName: 'Cities & Knights', status: 'failed', word: 'Failed' },
	{ id: family.houseRules, shortName: 'House Rules Pack', status: 'hand', word: 'By hand' },
	{ id: family.traders, shortName: 'Traders & Barbarians', status: 'pending', word: 'Pending' },
];

async function openShelfWithFamily(
	page: Page,
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<{ shelf: ShelfPage; family: CatanFamily }> {
	const family = await seedCatanFamily(request, mockBgg, dashboard);
	const shelf = new ShelfPage(page);
	await shelf.goto();
	await expect(shelf.familyToggle(family.catan)).toBeVisible();
	return { shelf, family };
}

test.describe('Shelf — a family opens to show its expansions', { tag: ['@162IT8'] }, () => {
	test('S1 — Show opens the band with a flag per expansion', async ({ page, request, mockBgg, jobsDashboard }) => {
		const { shelf, family } = await openShelfWithFamily(page, request, mockBgg, jobsDashboard);

		await shelf.familyToggle(family.catan).click();

		const band = shelf.familyBand('Catan');
		await expect(band).toBeVisible();
		await expect(shelf.card(family.catan, band)).toBeVisible();
		await expect(shelf.cardsIn(band)).toHaveCount(4);
		for (const { id, shortName, status, word } of expansionsOf(family)) {
			const card = shelf.card(id, band);
			await expect(card.getByText(shortName, { exact: true }), shortName).toBeVisible();
			await expect(card.getByText('for Catan', { exact: true }), shortName).toBeVisible();
			await expect(shelf.coverFlag(id), shortName).toHaveAttribute('data-status', status);
			await expect(shelf.coverFlag(id), shortName).toHaveText(word);
		}
		const toggle = shelf.familyToggle(family.catan);
		await expect(toggle).toHaveText('Hide expansions');
		await expect(toggle).toHaveAttribute('aria-expanded', 'true');
		await expect(toggle).toBeFocused();
		await mockBgg.releaseWrites();
	});

	test('S2 — Hide expansions closes the band', async ({ page, request, mockBgg, jobsDashboard }) => {
		const { shelf, family } = await openShelfWithFamily(page, request, mockBgg, jobsDashboard);
		await shelf.familyToggle(family.catan).click();
		await expect(shelf.familyBand('Catan')).toBeVisible();

		await shelf.familyToggle(family.catan).click();

		await expect(shelf.familyBand('Catan')).toHaveCount(0);
		await expect(shelf.familyToggle(family.catan)).toHaveText('Show');
		await expect(shelf.familyToggle(family.catan)).toHaveAttribute('aria-expanded', 'false');
		await expect(shelf.expansionCount(family.catan)).toBeVisible();
		await expect(shelf.count).toHaveText('1 base game · 3 expansions');
		await mockBgg.releaseWrites();
	});

	test('S3 — the band opens in List too', async ({ page, request, mockBgg, jobsDashboard }) => {
		const { shelf, family } = await openShelfWithFamily(page, request, mockBgg, jobsDashboard);
		await shelf.listButton.click();

		await shelf.familyToggle(family.catan).click();

		const band = shelf.familyBand('Catan');
		await expect(band).toBeVisible();
		for (const { id, shortName, status, word } of expansionsOf(family)) {
			await expect(shelf.card(id, band), shortName).toBeVisible();
			await expect(shelf.statusChip(id), shortName).toHaveAttribute('data-status', status);
			await expect(shelf.statusChip(id), shortName).toHaveText(word);
		}
		await mockBgg.releaseWrites();
	});

	test('S4 — phone: the expansion button opens the inline family, and covers open the family sheet', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		await page.setViewportSize(phoneViewport);
		const { shelf, family } = await openShelfWithFamily(page, request, mockBgg, jobsDashboard);
		const toggle = shelf.familyToggle(family.catan);
		const withProblem = [
			{ id: family.citiesAndKnights, word: 'Failed' },
			{ id: family.traders, word: 'Pending' },
		];

		await toggle.click();

		await expect(toggle).toHaveAttribute('aria-expanded', 'true');
		for (const { id, word } of withProblem) {
			await expect(shelf.card(id), word).toBeVisible();
			await expect(shelf.statusDot(id), word).toHaveAccessibleName(word);
			await expect(shelf.card(id), word).toContainText(word, { useInnerText: true });
		}
		await expect(shelf.card(family.houseRules)).toBeVisible();
		await expect(shelf.card(family.houseRules)).not.toContainText('By hand', { useInnerText: true });

		await toggle.click();

		for (const { id } of expansionsOf(family)) {
			await expect(shelf.card(id)).toBeHidden();
		}

		await shelf.phoneViewButton.click();
		await toggle.click();

		const sheet = shelf.familySheet;
		await expect(page.getByRole('dialog', { name: 'Catan', exact: true })).toBeVisible();
		await expect(sheet).toBeVisible();
		await expect(shelf.card(family.catan, sheet)).toBeVisible();
		await expect(shelf.card(family.houseRules, sheet)).toBeVisible();
		await expect(shelf.card(family.houseRules, sheet)).not.toContainText('By hand', { useInnerText: true });
		for (const { id, word } of withProblem) {
			await expect(shelf.card(id, sheet), word).toContainText(word, { useInnerText: true });
		}

		await shelf.sheetCloseButton.click();

		await expect(sheet).toBeHidden();
		await expect(toggle).toBeFocused();
		await mockBgg.releaseWrites();
	});
});
