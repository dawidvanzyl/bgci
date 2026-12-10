import { type Locator, type Page } from '@playwright/test';

export type Metric = 'rating' | 'weight' | 'ratingCount' | 'rank';

/** The History section of the open game page. */
export class HistoryPanel {
	readonly section: Locator;
	/** The buttons of the metric switch that the owner can see, in their order. */
	readonly metricButtons: Locator;
	readonly chart: Locator;
	/** The title of each point of the chosen chart. */
	readonly pointTitles: Locator;
	/** The line that replaces the charts when there is one snapshot. */
	readonly oneSnapshotLine: Locator;
	readonly table: Locator;
	readonly columns: Locator;
	readonly rows: Locator;
	/** Phone: the fold that holds the snapshot table. */
	readonly tableToggle: Locator;

	constructor(private readonly page: Page) {
		this.section = page.getByTestId('game-page').getByTestId('history-section');
		this.metricButtons = this.section.getByTestId(/^metric-/).filter({ visible: true });
		this.chart = this.section.getByTestId('history-chart');
		this.pointTitles = this.chart.locator('circle title');
		this.oneSnapshotLine = this.section.getByTestId('history-one-snapshot');
		this.table = this.section.getByTestId('history-table');
		this.columns = this.table.locator('th');
		this.rows = this.table.locator('tbody tr');
		this.tableToggle = this.section.getByTestId('history-table-toggle');
	}

	metric(metric: Metric): Locator {
		return this.section.getByTestId(`metric-${metric}`);
	}

	/** The image of the chart of the metric. Its accessible name gives the first and the last date. */
	chartImage(name: string): Locator {
		return this.chart.getByRole('img', {
			name: new RegExp(`^${name} from \\d{4}-\\d{2}-\\d{2} to \\d{4}-\\d{2}-\\d{2}$`),
		});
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
