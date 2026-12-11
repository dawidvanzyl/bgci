import { type Locator, type Page } from '@playwright/test';
import { expect } from '../fixtures/expect';

/** One job panel of Pulse. */
export class PulseJob {
	readonly state: Locator;
	readonly lastRun: Locator;
	readonly nextRun: Locator;
	readonly schedule: Locator;
	readonly result: Locator;

	constructor(readonly root: Locator) {
		this.state = root.getByTestId('job-state');
		this.lastRun = root.getByTestId('job-last-run');
		this.nextRun = root.getByTestId('job-next-run');
		this.schedule = root.getByTestId('job-schedule');
		this.result = root.getByTestId('job-result');
	}
}

/** The Pulse tab and its badge on the tab bar. */
export class PulsePage {
	readonly root: Locator;
	/** The Pulse link of the tab bar, on every page. */
	readonly tab: Locator;
	readonly badge: Locator;
	readonly heading: Locator;
	readonly collectionSync: PulseJob;
	readonly gameRefresh: PulseJob;
	readonly syncNow: Locator;
	readonly attention: Locator;
	readonly attentionHeading: Locator;
	readonly attentionItems: Locator;
	readonly allClear: Locator;
	readonly dashboardLink: Locator;

	constructor(private readonly page: Page) {
		this.root = page.getByTestId('pulse-page');
		this.tab = page.getByTestId('nav-pulse');
		this.badge = this.tab.getByTestId('pulse-badge');
		this.heading = this.root.getByRole('heading', { level: 1, name: 'Pulse', exact: true });
		this.collectionSync = new PulseJob(this.root.getByTestId('job-sync'));
		this.gameRefresh = new PulseJob(this.root.getByTestId('job-refresh'));
		this.syncNow = this.root.getByTestId('sync-now');
		this.attention = this.root.getByTestId('attention-panel');
		this.attentionHeading = this.attention.getByRole('heading', { level: 2 });
		this.attentionItems = this.attention.getByTestId('attention-item');
		this.allClear = this.attention.getByTestId('attention-empty');
		this.dashboardLink = this.root.getByTestId('link-dashboard');
	}

	/** Opens Pulse from the tab bar and waits for the Pulse page. */
	async open(): Promise<void> {
		await this.tab.click();
		// An assertion, so a page that never shows fails soon and names it.
		await expect(this.root).toBeVisible();
	}

	/** The item of Needs attention with this sentence. */
	item(sentence: string): Locator {
		return this.attentionItems.filter({ hasText: sentence });
	}

	itemKind(sentence: string): Locator {
		return this.item(sentence).getByTestId('attention-kind');
	}

	retryLink(sentence: string): Locator {
		return this.item(sentence).getByTestId('attention-retry');
	}

	/** The link of a game item. It opens the page of the game. */
	openGameLink(gameId: string): Locator {
		return this.attention.getByTestId(`attention-open-${gameId}`);
	}

	/** The address of the jobs dashboard that the app is configured with. */
	async dashboardUrl(): Promise<string> {
		return this.page.evaluate(
			() => (window as Window & { JOBS_DASHBOARD_URL?: string }).JOBS_DASHBOARD_URL ?? 'http://localhost:15003'
		);
	}
}
