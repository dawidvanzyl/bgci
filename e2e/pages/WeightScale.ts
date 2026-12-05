import { type Locator, type Page } from '@playwright/test';
import { weightLevels, type WeightLevelName } from '../fixtures/weightLevels';
import { expect } from '../fixtures/expect';

/** The weight scale panel that a weight badge opens. */
export class WeightScale {
	readonly panel: Locator;
	/** Every weight scale on the page, so a spec can see that only one is open. */
	readonly all: Locator;
	readonly title: Locator;
	readonly sub: Locator;
	readonly levels: Locator;
	readonly names: Locator;
	readonly ranges: Locator;
	readonly swatches: Locator;
	readonly here: Locator;
	readonly foot: Locator;

	constructor(page: Page) {
		this.panel = page.getByRole('dialog', { name: 'Weight scale' });
		this.all = page.getByTestId('weight-scale');
		this.title = this.panel.getByTestId('weight-scale-title');
		this.sub = this.panel.getByTestId('weight-scale-sub');
		this.levels = this.panel.getByTestId('weight-scale-level');
		this.names = this.panel.getByTestId('weight-scale-name');
		this.ranges = this.panel.getByTestId('weight-scale-range');
		this.swatches = this.panel.getByTestId('weight-scale-swatch');
		this.here = this.panel.getByTestId('weight-scale-here').filter({ visible: true });
		this.foot = this.panel.getByTestId('weight-scale-foot');
	}

	/** The five rows in order with names, ranges and colours, and only the level of the game marked. */
	async expectLevels(current: WeightLevelName): Promise<void> {
		await expect(this.levels).toHaveCount(weightLevels.length);
		for (const [index, level] of weightLevels.entries()) {
			// The marker of the current level may sit inside the name element.
			await expect(this.names.nth(index)).toHaveText(new RegExp(`^\\s*${level.name}(\\s*this game)?\\s*$`));
			await expect(this.ranges.nth(index)).toHaveText(level.range);
			await expect(this.names.nth(index)).toHaveCSS('color', level.colour);
			await expect(this.swatches.nth(index)).toHaveCSS('border-top-color', level.colour);
		}
		const currentRows = this.panel.locator('[data-testid="weight-scale-level"][aria-current="true"]');
		await expect(currentRows).toHaveCount(1);
		await expect(currentRows.getByTestId('weight-scale-name')).toContainText(current);
		await expect(currentRows.getByTestId('weight-scale-here')).toHaveText('this game');
		await expect(this.here).toHaveCount(1);
		await expect(this.levels.filter({ hasText: 'this game' })).toHaveCount(1);
	}
}
