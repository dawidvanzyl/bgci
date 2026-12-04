import { type Locator, type Page } from '@playwright/test';
import { expect } from '../fixtures/expect';

/** The History tab of the Info dialog, and the History line of an expanded expansion row. */
export class HistoryPanel {
	/** The tab buttons of the open dialog that the owner can see, in their order. */
	readonly tabs: Locator;
	readonly infoTab: Locator;
	readonly historyTab: Locator;
	readonly panel: Locator;
	readonly trend: Locator;
	readonly trendTitle: Locator;
	/** The line that replaces the charts when there is one snapshot. */
	readonly trendMessage: Locator;
	readonly charts: Locator;
	readonly chartNames: Locator;
	readonly snapshotsTitle: Locator;
	readonly table: Locator;
	readonly columns: Locator;
	readonly rows: Locator;

	constructor(private readonly page: Page) {
		const tabBar = page.locator('#modal-tabs');
		this.tabs = tabBar.getByRole('button');
		this.infoTab = tabBar.locator('button.modal-tab-btn[data-tab="info"]');
		this.historyTab = tabBar.locator('button.modal-tab-btn[data-tab="history"]');
		this.panel = page.locator('#history-tab-content');
		this.trend = this.panel.getByTestId('history-trend');
		this.trendTitle = this.trend.locator('.exp-section-title');
		this.trendMessage = this.panel.getByTestId('history-trend-message');
		this.charts = this.panel.getByTestId('history-chart');
		this.chartNames = this.charts.locator('.hist-chart-name');
		this.snapshotsTitle = this.panel.getByTestId('history-snapshots-title');
		this.table = this.panel.getByTestId('history-table');
		this.columns = this.table.locator('th');
		this.rows = this.table.locator('tbody tr');
	}

	/** The image of the chart with the name. Its accessible name gives the first and the last date. */
	chartImage(name: string): Locator {
		return this.charts.getByRole('img', {
			name: new RegExp(`^${name} from \\d{4}-\\d{2}-\\d{2} to \\d{4}-\\d{2}-\\d{2}$`),
		});
	}

	/** Opens the History tab of the open Info dialog. */
	async open(): Promise<void> {
		await expect(this.historyTab).toHaveText('History');
		await this.historyTab.click();
		await expect(this.panel).toBeVisible();
	}

	/** Today in the local calendar of the browser, as `YYYY-MM-DD`, so it comes from the same clock as the page. */
	async today(): Promise<string> {
		return this.page.evaluate(() => {
			const now = new Date();
			const twoDigits = (value: number): string => String(value).padStart(2, '0');
			return `${now.getFullYear()}-${twoDigits(now.getMonth() + 1)}-${twoDigits(now.getDate())}`;
		});
	}
}
