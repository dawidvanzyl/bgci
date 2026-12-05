import type { Locator, Page } from '@playwright/test';
import { expect } from './expect';

/** A point in the page padding at the left edge, where no view has an element. */
const emptySpot = { x: 5, y: 700 };

export async function hoverEmptySpot(page: Page): Promise<void> {
	await page.mouse.move(emptySpot.x, emptySpot.y);
}

export async function clickEmptySpot(page: Page): Promise<void> {
	await page.mouse.click(emptySpot.x, emptySpot.y);
}

/** Waits until the fonts are loaded and the transitions of the element and of its ancestors have ended. */
export async function settle(locator: Locator): Promise<void> {
	await expect(locator).toBeVisible();
	await waitForTransitions(locator);
}

/** As `settle`, for an element that may be hidden. A delayed transition counts, so a late change is not missed. */
export async function waitForTransitions(locator: Locator): Promise<void> {
	await locator.evaluate(async (element) => {
		await document.fonts.ready;
		await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));
		const animations: Animation[] = [];
		for (let node: Element | null = element; node; node = node.parentElement) {
			animations.push(...node.getAnimations());
		}
		await Promise.all(animations.map((animation) => animation.finished.catch(() => undefined)));
	});
}

/** The tooltip is on screen, fully opaque, and holds exactly the text. */
export async function expectTooltipShown(tooltip: Locator, text: string): Promise<void> {
	await expect(tooltip).toBeVisible();
	await expect(tooltip).toHaveText(text);
	await expect(tooltip).toHaveCSS('opacity', '1');
}

/**
 * The ways in which the box of the element leaves the viewport (left, right and top edge), the dialog that holds it,
 * or, with `clippingAncestors`, an ancestor that clips its content. Each limit has a tolerance of 1px for the boxes.
 */
async function boxProblems(locator: Locator, clippingAncestors: boolean): Promise<string[]> {
	return locator.evaluate((element, walk) => {
		const problems: string[] = [];
		const box = element.getBoundingClientRect();
		const where = `box ${box.left},${box.top} to ${box.right},${box.bottom}`;
		if (box.width === 0 || box.height === 0) problems.push(`the element has no size: ${where}`);
		if (box.left < 0) problems.push(`leaves the viewport at the left: ${where}`);
		if (box.right > window.innerWidth) problems.push(`leaves the viewport of ${window.innerWidth}px: ${where}`);
		if (box.top < 0) problems.push(`leaves the viewport at the top: ${where}`);
		const mustHold = (container: Element, label: string): void => {
			const outer = container.getBoundingClientRect();
			if (
				box.left < outer.left - 1 ||
				box.right > outer.right + 1 ||
				box.top < outer.top - 1 ||
				box.bottom > outer.bottom + 1
			) {
				problems.push(`leaves ${label} ${outer.left},${outer.top} to ${outer.right},${outer.bottom}: ${where}`);
			}
		};
		const modal = element.closest('.modal');
		if (modal) mustHold(modal, 'the dialog');
		for (let node = walk ? element.parentElement : null; node; node = node.parentElement) {
			const style = getComputedStyle(node);
			if (style.overflowX !== 'visible' || style.overflowY !== 'visible') {
				mustHold(node, `the clipping <${node.tagName.toLowerCase()} class="${node.className}">`);
			}
			if (node === document.body) break;
		}
		return problems;
	}, clippingAncestors);
}

/** The element is inside the viewport at the left, right and top edge, and inside the dialog that holds it. */
export async function expectInViewport(locator: Locator): Promise<void> {
	await settle(locator);
	expect(await boxProblems(locator, false)).toEqual([]);
}

/**
 * A tooltip takes no pointer events, so the check is geometric: it is inside the viewport, inside the dialog that holds
 * it and inside every ancestor that clips its content.
 */
export async function expectTooltipNotClipped(tooltip: Locator): Promise<void> {
	await settle(tooltip);
	expect(await boxProblems(tooltip, true)).toEqual([]);
}

/** Scrolls the window, and no other box, until the bottom edge of the element is in the viewport. */
async function scrollWindowToBottomOf(locator: Locator): Promise<void> {
	await locator.evaluate((element) => {
		const below = element.getBoundingClientRect().bottom - window.innerHeight;
		if (below > 0) window.scrollBy(0, below);
	});
}

/**
 * A panel takes pointer events: it is inside the viewport and inside the dialog that holds it, and the point 4px inside
 * each of its corners hits the panel or a part of it.
 */
export async function expectPanelNotClipped(panel: Locator): Promise<void> {
	await settle(panel);
	await scrollWindowToBottomOf(panel);
	await waitForTransitions(panel);
	expect(await boxProblems(panel, false)).toEqual([]);
	const covered = await panel.evaluate((element) => {
		const box = element.getBoundingClientRect();
		const corners = {
			'top left': [box.left + 4, box.top + 4],
			'top right': [box.right - 4, box.top + 4],
			'bottom left': [box.left + 4, box.bottom - 4],
			'bottom right': [box.right - 4, box.bottom - 4],
		};
		return Object.entries(corners)
			.filter(([, [x, y]]) => !element.contains(document.elementFromPoint(x, y)))
			.map(([corner]) => corner);
	});
	expect(covered, 'corners of the panel that are clipped or covered').toEqual([]);
}

export interface EdgeCards {
	/** The position, in the card list, of the first-row card with the smallest left edge. */
	leftmost: number;
	/** The position of the first-row card with the largest right edge. */
	rightmost: number;
	firstRowCount: number;
}

/** The outer cards of the first row of the grid. It does not depend on the sort order. */
export async function firstRowEdgeCards(cards: Locator): Promise<EdgeCards> {
	await expect(cards.first()).toBeVisible();
	await waitForTransitions(cards.first());
	return cards.evaluateAll((elements) => {
		const boxes = elements.map((element, index) => ({ index, box: element.getBoundingClientRect() }));
		const top = Math.min(...boxes.map((entry) => entry.box.top));
		const firstRow = boxes.filter((entry) => Math.abs(entry.box.top - top) <= 4);
		const byLeft = [...firstRow].sort((a, b) => a.box.left - b.box.left);
		return { leftmost: byLeft[0].index, rightmost: byLeft[byLeft.length - 1].index, firstRowCount: firstRow.length };
	});
}
