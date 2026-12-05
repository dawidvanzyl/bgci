import type { Locator, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import {
	clickEmptySpot,
	expectPanelNotClipped,
	firstRowEdgeCards,
	settle,
	waitForTransitions,
} from '../../fixtures/geometry';
import { tabUntilFocused } from '../../fixtures/keyboard';
import { addFourJourneymanGames, quietHarbour } from '../../fixtures/weightLevels';
import { CollectionPage } from '../../pages/CollectionPage';
import { WeightBadge } from '../../pages/WeightBadge';
import { WeightScale } from '../../pages/WeightScale';

const eastPier = 'East Pier';
const journeymanFoot = 'This game: BGG weight 1.54';

/** Quiet Harbour, a hand game with the weight 1.54, listed in the List view. */
async function seedQuietHarbourInList(collection: CollectionPage): Promise<WeightBadge> {
	await collection.goto();
	await collection.addGame({ name: quietHarbour, weight: '1.54' });
	await collection.setView('List');
	return collection.weightBadge(quietHarbour);
}

async function openScale(weight: WeightBadge, scale: WeightScale): Promise<void> {
	await expect(weight.badge).toBeVisible();
	await weight.badge.click();
	await expect(scale.panel).toBeVisible();
}

async function expectClosed(weight: WeightBadge, scale: WeightScale): Promise<void> {
	await expect(scale.all).toBeHidden();
	await expect(weight.badge).toHaveAttribute('aria-expanded', 'false');
}

async function expectRowNotExpanded(collection: CollectionPage, name: string): Promise<void> {
	await expect(collection.listRowHeader(name)).toHaveAttribute('aria-expanded', 'false');
	await expect(collection.listRowDetail(name)).toBeHidden();
}

/** The panel is 280px wide, starts directly under the badge and shares its left or its right edge. */
async function expectDirectlyUnder(badge: Locator, panel: Locator): Promise<void> {
	await settle(panel);
	const boxes = await panel.evaluate(
		(element, trigger) => {
			const own = element.getBoundingClientRect();
			const above = (trigger as Element).getBoundingClientRect();
			return {
				width: own.width,
				gap: own.top - above.bottom,
				edgeOffset: Math.min(Math.abs(own.left - above.left), Math.abs(own.right - above.right)),
			};
		},
		await badge.elementHandle()
	);
	expect(Math.abs(boxes.width - 280), `width of ${boxes.width}px`).toBeLessThanOrEqual(2);
	expect(boxes.gap, 'gap under the badge').toBeGreaterThanOrEqual(-1);
	expect(boxes.gap, 'gap under the badge').toBeLessThanOrEqual(8);
	expect(boxes.edgeOffset, 'offset from the nearer edge of the badge').toBeLessThanOrEqual(1);
}

/** Opens the scale of the badge, checks that it is on screen and opens no dialog, and closes it with an outside click. */
async function openAndCloseOnScreen(page: Page, weight: WeightBadge): Promise<void> {
	const scale = new WeightScale(page);
	await openScale(weight, scale);
	await scale.expectLevels('Journeyman');
	await expectPanelNotClipped(scale.panel);
	await expect(new CollectionPage(page).dialog).toBeHidden();

	await clickEmptySpot(page);

	await expectClosed(weight, scale);
}

test.describe('Weight scale — a click on the weight badge shows the five levels', { tag: ['@155IT6'] }, () => {
	test('S1 — click in the list view opens the full scale, and the row does not expand', async ({ page }) => {
		const collection = new CollectionPage(page);
		const weight = await seedQuietHarbourInList(collection);
		const scale = new WeightScale(page);

		await openScale(weight, scale);

		await expect(scale.title).toHaveText('Weight scale');
		await expect(scale.sub).toHaveText('Box Dragon levels from the BGG weight (1–5)');
		await scale.expectLevels('Journeyman');
		await expect(scale.foot).toHaveText(journeymanFoot);
		await expect(weight.badge).toHaveAttribute('aria-expanded', 'true');
		await weight.badge.hover();
		await waitForTransitions(weight.tooltip);
		await expect(weight.tooltip).toBeHidden();
		await expectRowNotExpanded(collection, quietHarbour);
		await expect(collection.dialog).toBeHidden();
		await expectDirectlyUnder(weight.badge, scale.panel);
		await expectPanelNotClipped(scale.panel);
	});

	test('S2 — the scale closes on outside click, on Escape and on a second click', async ({ page }) => {
		const collection = new CollectionPage(page);
		const weight = await seedQuietHarbourInList(collection);
		const scale = new WeightScale(page);

		await openScale(weight, scale);
		await clickEmptySpot(page);
		await expectClosed(weight, scale);
		await expectRowNotExpanded(collection, quietHarbour);

		await openScale(weight, scale);
		await page.keyboard.press('Escape');
		await expectClosed(weight, scale);
		await expectRowNotExpanded(collection, quietHarbour);

		await openScale(weight, scale);
		await weight.badge.click();
		await expectClosed(weight, scale);
		await expectRowNotExpanded(collection, quietHarbour);

		await openScale(weight, scale);
		await scale.levels.nth(2).click();
		await expect(scale.panel).toBeVisible();
		await expect(weight.badge).toHaveAttribute('aria-expanded', 'true');
		await expectRowNotExpanded(collection, quietHarbour);
	});

	test('S3 — keyboard opening, and one scale at a time', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await collection.addGame({ name: eastPier, weight: '5' });
		const quiet = await seedQuietHarbourInList(collection);
		const east = collection.weightBadge(eastPier);
		const scale = new WeightScale(page);

		await expect(quiet.badge).toBeVisible();
		await collection.listRowHeader(quietHarbour).focus();
		await tabUntilFocused(page, quiet.badge, 3);
		await page.keyboard.press('Enter');

		await expect(scale.panel).toBeVisible();
		await scale.expectLevels('Journeyman');
		await expectRowNotExpanded(collection, quietHarbour);

		await east.badge.click();

		await expect(scale.all).toHaveCount(1);
		await scale.expectLevels('Grandmaster');
		await expect(scale.foot).toHaveText('This game: BGG weight 5.00');
		await expect(east.badge).toHaveAttribute('aria-expanded', 'true');
		await expect(quiet.badge).toHaveAttribute('aria-expanded', 'false');
		await expectRowNotExpanded(collection, eastPier);
	});

	test('S4 — the same scale in the game dialog', async ({ page, request, mockBgg }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await mockBgg.setGameMetrics(catanBggId, { weight: 1.54 });
		await seedSentGame(collection, request, 'catan', 'Catan');
		await collection.reload();
		const hero = collection.heroWeightBadge();
		const scale = new WeightScale(page);

		await collection.openInfo('Catan');
		await openScale(hero, scale);

		await scale.expectLevels('Journeyman');
		await expect(scale.foot).toHaveText(journeymanFoot);
		await expectPanelNotClipped(scale.panel);

		await page.keyboard.press('Escape');

		await expectClosed(hero, scale);
		await expect(collection.dialog).toBeVisible();

		await openScale(hero, scale);
		await collection.closeModal();
		await collection.openInfo('Catan');

		await expect(hero.badge).toBeVisible();
		await expectClosed(hero, scale);
	});

	test('S5 — large and details views open the scale on screen and open no dialog', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await addFourJourneymanGames(collection);
		await collection.setView('Large icons');
		await expect(collection.cards).toHaveCount(4);
		const edges = await firstRowEdgeCards(collection.cards);
		expect(edges.firstRowCount, 'cards in the first row').toBe(4);

		for (const index of [edges.leftmost, edges.rightmost]) {
			await openAndCloseOnScreen(page, new WeightBadge(collection.cards.nth(index)));
		}

		await collection.setView('Details');
		await openAndCloseOnScreen(page, collection.weightBadge(quietHarbour));
	});
});
