import { expect, test } from '../../fixtures/base';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { expectTooltipNotClipped, expectTooltipShown, firstRowEdgeCards } from '../../fixtures/geometry';
import { tabUntilFocused } from '../../fixtures/keyboard';
import { addFourJourneymanGames, journeymanTooltip, quietHarbour } from '../../fixtures/weightLevels';
import { CollectionPage } from '../../pages/CollectionPage';
import { WeightBadge } from '../../pages/WeightBadge';

const bareTable = 'Bare Table';

const boundGames = [
	{ name: 'North Pier', weight: '1.5', badge: 'Apprentice', tooltip: 'BGG weight 1.50 / 5 · Apprentice (1.00–1.50)' },
	{ name: 'South Pier', weight: '1.51', badge: 'Journeyman', tooltip: 'BGG weight 1.51 / 5 · Journeyman (1.51–2.40)' },
	{ name: 'East Pier', weight: '5', badge: 'Grandmaster', tooltip: 'BGG weight 5.00 / 5 · Grandmaster (4.21–5.00)' },
	{ name: 'West Pier', weight: '2', badge: 'Journeyman', tooltip: 'BGG weight 2.00 / 5 · Journeyman (1.51–2.40)' },
];

/** Quiet Harbour, a hand game with the weight 1.54, listed in the List view. */
async function seedQuietHarbourInList(collection: CollectionPage): Promise<WeightBadge> {
	await collection.goto();
	await collection.addGame({ name: quietHarbour, weight: '1.54' });
	await collection.setView('List');
	return collection.weightBadge(quietHarbour);
}

/** Moves the keyboard focus with Tab from the row of Quiet Harbour to its weight badge. */
async function focusBadgeByKeyboard(collection: CollectionPage, weight: WeightBadge): Promise<void> {
	await expect(weight.badge).toHaveText('Journeyman');
	const row = collection.listRowHeader(quietHarbour);
	await row.focus();
	await tabUntilFocused(row.page(), weight.badge, 3);
}

async function hoverAndExpectTooltip(weight: WeightBadge, text: string): Promise<void> {
	await expect(weight.badge).toBeVisible();
	await weight.badge.hover();
	await expectTooltipShown(weight.tooltip, text);
}

test.describe('Weight badge — a tooltip gives the BGG weight behind the level', { tag: ['@155IT5'] }, () => {
	test('S1 — hover in the list view', async ({ page }) => {
		const collection = new CollectionPage(page);
		const weight = await seedQuietHarbourInList(collection);

		await expect(weight.badge).toHaveText('Journeyman');
		await expect(weight.tooltip).toBeHidden();

		await hoverAndExpectTooltip(weight, journeymanTooltip);

		await expectTooltipNotClipped(weight.tooltip);
		await expect(collection.listRowHeader(quietHarbour)).toHaveAttribute('aria-expanded', 'false');
		await expect(collection.listRowDetail(quietHarbour)).toBeHidden();
	});

	test('S2 — keyboard focus', async ({ page }) => {
		const collection = new CollectionPage(page);
		const weight = await seedQuietHarbourInList(collection);

		await focusBadgeByKeyboard(collection, weight);

		// No delay before the tooltip shows on keyboard focus.
		await expect(weight.tooltip).toHaveCSS('transition-delay', /^0s(, 0s)*$/);
		await expectTooltipShown(weight.tooltip, journeymanTooltip);
		await expect(weight.badge).toHaveAccessibleDescription(journeymanTooltip);
		await expect(weight.badge).toHaveAccessibleName('Journeyman');
		await expect(collection.listRowHeader(quietHarbour)).toHaveAttribute('aria-expanded', 'false');
		await expect(collection.listRowDetail(quietHarbour)).toBeHidden();
	});

	test('S3 — the same tooltip in every view that shows the badge and in the game dialog', async ({
		page,
		request,
		mockBgg,
	}) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: quietHarbour, weight: '1.54' });
		await mockBgg.setGameMetrics(catanBggId, { weight: 1.54 });
		await seedSentGame(collection, request, 'catan', 'Catan');
		await collection.reload();
		const weight = collection.weightBadge(quietHarbour);

		for (const mode of ['Large icons', 'Details'] as const) {
			await collection.setView(mode);
			await hoverAndExpectTooltip(weight, journeymanTooltip);
			await expectTooltipNotClipped(weight.tooltip);
		}

		for (const { mode, cardClass } of [
			{ mode: 'Medium icons', cardClass: /\bgame-card--medium\b/ },
			{ mode: 'Small icons', cardClass: /\bgame-card--small\b/ },
		] as const) {
			await collection.setView(mode);
			const card = collection.card(quietHarbour);
			await expect(card).toHaveClass(cardClass);
			await expect(card.locator('.badge-difficulty').filter({ visible: true })).toHaveCount(0);
		}

		await collection.openInfo('Catan');
		const hero = collection.heroWeightBadge();
		await hoverAndExpectTooltip(hero, journeymanTooltip);
		await expectTooltipNotClipped(hero.tooltip);
	});

	test('S4 — two decimals and the range at the level bounds', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		for (const { name, weight } of boundGames) {
			await collection.addGame({ name, weight });
		}
		await collection.setView('List');

		for (const { name, badge, tooltip } of boundGames) {
			const weight = collection.weightBadge(name);
			await expect(weight.badge).toHaveText(badge);
			await hoverAndExpectTooltip(weight, tooltip);
		}
	});

	test('S5 — no weight, no badge; Escape hides the tooltip', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: bareTable });
		const weight = await seedQuietHarbourInList(collection);

		const bare = collection.card(bareTable);
		await expect(bare).toHaveClass(/\bgame-card--list\b/);
		await expect(bare.locator('.badge-difficulty')).toHaveCount(0);
		await expect(new WeightBadge(bare).badge).toHaveCount(0);
		await expect(new WeightBadge(bare).tooltip).toHaveCount(0);
		await expect(bare).not.toContainText('BGG weight');

		await focusBadgeByKeyboard(collection, weight);
		await expectTooltipShown(weight.tooltip, journeymanTooltip);
		await page.keyboard.press('Escape');

		await expect(weight.tooltip).toBeHidden();
	});

	test('S6 — the tooltip stays on screen in the first and the last column of the Large view', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addFourJourneymanGames(collection);
		await collection.setView('Large icons');
		await expect(collection.cards).toHaveCount(4);
		const edges = await firstRowEdgeCards(collection.cards);
		expect(edges.firstRowCount, 'cards in the first row').toBe(4);

		for (const index of [edges.leftmost, edges.rightmost]) {
			const weight = new WeightBadge(collection.cards.nth(index));
			await hoverAndExpectTooltip(weight, journeymanTooltip);
			await expectTooltipNotClipped(weight.tooltip);
		}
	});
});
