import { type Locator, type Page } from '@playwright/test';
import { expect } from '../fixtures/expect';

/** One of the two job sections of the panel. */
export class SyncJobSection {
	readonly result: Locator;
	readonly runTime: Locator;
	readonly message: Locator;
	readonly schedule: Locator;
	readonly nextRun: Locator;
	readonly counts: Locator;
	readonly noRun: Locator;

	constructor(readonly root: Locator) {
		this.result = root.getByTestId('sync-result');
		this.runTime = root.getByTestId('sync-run-time');
		this.message = root.getByTestId('sync-run-message');
		this.schedule = root.getByText('Runs daily and when you click Sync BGG', { exact: true });
		this.nextRun = root.getByTestId('sync-next-run');
		this.counts = root.getByTestId('sync-refresh-counts');
		this.noRun = root.getByTestId('sync-no-run');
	}
}

/** One row of Recent errors. */
export class SyncErrorRow {
	readonly job: Locator;
	readonly result: Locator;
	readonly message: Locator;
	readonly failedGames: Locator;
	readonly showDetails: Locator;
	readonly hideDetails: Locator;

	constructor(readonly root: Locator) {
		this.job = root.getByTestId('sync-error-job');
		this.result = root.getByTestId('sync-result');
		this.message = root.getByTestId('sync-error-msg');
		this.failedGames = root.getByTestId('sync-error-game');
		this.showDetails = root.getByRole('button', { name: 'Show details', exact: true });
		this.hideDetails = root.getByRole('button', { name: 'Hide details', exact: true });
	}
}

/** The sync status button of the header and the panel that it opens. */
export class SyncStatusPanel {
	readonly button: Locator;
	/** The element that holds the status button and that the panel is aligned to. */
	readonly buttonWrapper: Locator;
	readonly icon: Locator;
	readonly panel: Locator;
	readonly dialog: Locator;
	readonly headings: Locator;
	readonly membership: SyncJobSection;
	readonly refresh: SyncJobSection;
	readonly errors: Locator;
	readonly errorRows: Locator;
	readonly noErrors: Locator;
	readonly showAllButton: Locator;

	constructor(private readonly page: Page) {
		this.button = page.locator('#sync-status-line');
		this.buttonWrapper = this.button.locator('xpath=..');
		this.icon = this.button.getByTestId('sync-status-icon');
		this.panel = page.locator('#sync-panel');
		this.dialog = page.getByRole('dialog', { name: 'BGG sync status' });
		this.headings = this.panel.getByRole('heading');
		this.membership = new SyncJobSection(this.panel.getByTestId('sync-section-membership'));
		this.refresh = new SyncJobSection(this.panel.getByTestId('sync-section-refresh'));
		this.errors = this.panel.getByTestId('sync-section-errors');
		this.errorRows = this.errors.locator('li[data-testid="sync-error-item"]');
		this.noErrors = this.errors.getByTestId('sync-errors-empty');
		this.showAllButton = this.errors.getByRole('button', { name: /^Show all/ });
	}

	/** The newest row of Recent errors, which is the first one. */
	newestError(): SyncErrorRow {
		return new SyncErrorRow(this.errorRows.first());
	}

	async open(): Promise<void> {
		// A click on a missing button would wait for the whole test timeout. This check fails soon and names it.
		await expect(this.button).toBeVisible();
		await this.button.click();
		await this.panel.waitFor();
	}

	/** Clicks the lower left corner of the window, which holds no control. */
	async clickOutside(): Promise<void> {
		const height = this.page.viewportSize()?.height ?? 720;
		await this.page.mouse.click(5, height - 5);
	}

	/**
	 * The text that a user sees in the smallest block that holds the three sync and add controls, and the text of those
	 * three controls, both read in one step and without any white space. The two differ when anything else shows beside
	 * the controls.
	 */
	async headerActionsText(): Promise<{ all: string; controls: string }> {
		return this.button.evaluate((statusButton) => {
			const seen = (element: Element | null): string =>
				element instanceof HTMLElement ? element.innerText.replace(/\s+/g, '') : '';
			const others = ['#btn-sync-bgg', '#btn-add-manual'].map((selector) => document.querySelector(selector));
			let block: Element | null = statusButton;
			while (block && !others.every((other) => block?.contains(other))) {
				block = block.parentElement;
			}
			return {
				all: seen(block),
				controls: [statusButton, ...others].map((element) => seen(element)).join(''),
			};
		});
	}
}
