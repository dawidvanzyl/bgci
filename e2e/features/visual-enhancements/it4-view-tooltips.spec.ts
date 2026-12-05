import { expect, test } from '../../fixtures/base';
import { expectInViewport, expectTooltipShown, hoverEmptySpot } from '../../fixtures/geometry';
import { tabUntilFocused } from '../../fixtures/keyboard';
import { CollectionPage, type ViewMode } from '../../pages/CollectionPage';

const views: { mode: ViewMode; tooltip: string }[] = [
	{ mode: 'Large icons', tooltip: 'Large icons — big covers with all badges and details' },
	{ mode: 'Medium icons', tooltip: 'Medium icons — covers with the key badges' },
	{ mode: 'Small icons', tooltip: 'Small icons — compact covers with the rating only' },
	{ mode: 'List', tooltip: 'List — one row per game; click a row to expand it' },
	{ mode: 'Details', tooltip: 'Details — cover, badges and description side by side' },
];

/** No view tooltip is visible, apart from the one of the given view. */
async function expectNoViewTooltipBut(collection: CollectionPage, shown?: ViewMode): Promise<void> {
	for (const { mode } of views.filter((view) => view.mode !== shown)) {
		await expect(collection.viewTooltip(mode), `the tooltip of ${mode}`).toBeHidden();
	}
}

test.describe('View types — each view button explains itself in a tooltip', { tag: ['@155IT4'] }, () => {
	test('S1 — hover shows each tooltip, and moving away hides it', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();

		for (const { mode, tooltip } of views) {
			await expectNoViewTooltipBut(collection);

			await collection.viewButton(mode).hover();

			await expectTooltipShown(collection.viewTooltip(mode), tooltip);
			await expectNoViewTooltipBut(collection, mode);
			await expectInViewport(collection.viewTooltip(mode));

			await hoverEmptySpot(page);

			await expect(collection.viewTooltip(mode)).toBeHidden();
		}
	});

	test('S2 — keyboard focus shows each tooltip', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();

		await tabUntilFocused(page, collection.viewButton(views[0].mode));
		await expectTooltipShown(collection.viewTooltip(views[0].mode), views[0].tooltip);

		for (const [index, { mode, tooltip }] of views.slice(1).entries()) {
			await page.keyboard.press('Tab');

			await expect(collection.viewButton(mode)).toBeFocused();
			await expectTooltipShown(collection.viewTooltip(mode), tooltip);
			await expect(collection.viewTooltip(views[index].mode)).toBeHidden();
		}
	});

	test('S3 — names, descriptions and no native title', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();

		for (const { mode, tooltip } of views) {
			const button = collection.viewButton(mode);
			await expect(button).toHaveAccessibleName(mode);
			await expect(button).toHaveAccessibleDescription(tooltip);
			await expect(button).not.toHaveAttribute('title');
		}

		await collection.setView('List');
		await expect(collection.viewButton('List')).toHaveClass(/\bactive\b/);
		await expect(collection.viewButton('Large icons')).not.toHaveClass(/\bactive\b/);

		await collection.setView('Large icons');
		await expect(collection.viewButton('Large icons')).toHaveClass(/\bactive\b/);
		await expect(collection.viewButton('List')).not.toHaveClass(/\bactive\b/);
	});

	test('S4 — Escape hides a focused tooltip, and Details stays inside the header', async ({ page }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		const details = views[views.length - 1];
		const tooltip = collection.viewTooltip(details.mode);

		await tabUntilFocused(page, collection.viewButton(details.mode));

		await expectTooltipShown(tooltip, details.tooltip);
		await expectInViewport(tooltip);
		const tooltipBox = await collection.box(tooltip);
		const headerBox = await collection.box(collection.header);
		expect(tooltipBox.right, 'the right edge of the tooltip').toBeLessThanOrEqual(headerBox.right);

		await page.keyboard.press('Escape');

		await expect(tooltip).toBeHidden();
	});
});
