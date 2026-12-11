import { type Locator, type Page } from '@playwright/test';
import { expect } from '../fixtures/expect';

/** The Charts tab. */
export class ChartsPage {
	readonly root: Locator;
	/** The Charts link of the tab bar, on every page. */
	readonly tab: Locator;
	/** Visually hidden, so assert that it is attached, not that it is visible. */
	readonly heading: Locator;

	constructor(page: Page) {
		this.root = page.getByTestId('charts-page');
		this.tab = page.getByTestId('nav-charts');
		this.heading = this.root.getByRole('heading', { level: 1, name: 'Charts', exact: true });
	}

	/** Opens Charts from the tab bar and waits for the Charts page. */
	async open(): Promise<void> {
		await this.tab.click();
		// An assertion, so a page that never shows fails soon and names it.
		await expect(this.root).toBeVisible();
	}
}
