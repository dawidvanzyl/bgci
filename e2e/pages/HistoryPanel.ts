import { type Locator, type Page } from '@playwright/test';
import { waitForTransitions } from '../fixtures/geometry';

export type Metric = 'all' | 'rating' | 'weight' | 'ratingCount' | 'rank';

/** A metric that has its own row in the All chart. */
export type RowMetric = Exclude<Metric, 'all'>;

export interface Box {
	top: number;
	right: number;
	bottom: number;
	left: number;
}

export interface TextSize {
	hook: string;
	/** The rendered size in CSS pixels. */
	size: number;
}

/** The History section of the open game page. */
export class HistoryPanel {
	readonly section: Locator;
	/** The buttons of the metric switch that the owner can see, in their order. */
	readonly metricButtons: Locator;
	readonly chart: Locator;
	/** The chart of one metric and the chart of All, whichever the section holds. */
	readonly charts: Locator;
	/** The chart of All with its readout. */
	readonly stack: Locator;
	readonly stackChart: Locator;
	/** The metric rows of the All chart, in their order. */
	readonly stackRows: Locator;
	/** The line of each snapshot in the All chart, oldest first. */
	readonly snapshotLines: Locator;
	readonly firstDate: Locator;
	readonly lastDate: Locator;
	readonly readoutDate: Locator;
	/** The values of the readout, in their order. */
	readonly readoutValues: Locator;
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
		this.charts = this.section.getByTestId(/^history-(chart|all)$/);
		this.stack = this.section.getByTestId('history-all');
		this.stackChart = this.stack.getByTestId('history-all-chart');
		this.stackRows = this.stackChart.getByTestId(/^history-all-row-/);
		this.snapshotLines = this.stackChart.getByTestId('history-all-snapshot');
		this.firstDate = this.stackChart.getByTestId('history-all-first-date');
		this.lastDate = this.stackChart.getByTestId('history-all-last-date');
		const readout = this.stack.getByTestId('history-all-readout');
		this.readoutDate = readout.getByTestId('history-all-readout-date');
		this.readoutValues = readout.getByTestId(/^history-all-readout-(rating|ratingCount|rank|weight)$/);
		this.oneSnapshotLine = this.section.getByTestId('history-one-snapshot');
		this.table = this.section.getByTestId('history-table');
		this.columns = this.table.locator('th');
		this.rows = this.table.locator('tbody tr');
		this.tableToggle = this.section.getByTestId('history-table-toggle');
	}

	metric(metric: Metric): Locator {
		return this.section.getByTestId(`metric-${metric}`);
	}

	stackRow(metric: RowMetric): Locator {
		return this.stackChart.getByTestId(`history-all-row-${metric}`);
	}

	rowLabel(metric: RowMetric): Locator {
		return this.stackRow(metric).getByTestId('history-all-label');
	}

	rowRange(metric: RowMetric): Locator {
		return this.stackRow(metric).getByTestId('history-all-range');
	}

	/** The on-screen boxes of the label and of the line of a row. */
	async rowBoxes(metric: RowMetric): Promise<{ label: Box; line: Box }> {
		await waitForTransitions(this.stackChart);
		const box = (element: Element): Box => {
			const { top, right, bottom, left } = element.getBoundingClientRect();
			return { top, right, bottom, left };
		};
		return {
			label: await this.rowLabel(metric).evaluate(box),
			line: await this.stackRow(metric).getByTestId('history-all-line').evaluate(box),
		};
	}

	/** The horizontal position of each snapshot line, from the left edge of the All chart. */
	async snapshotOffsets(): Promise<number[]> {
		await waitForTransitions(this.stackChart);
		return this.stackChart.evaluate((chart) => {
			const left = chart.getBoundingClientRect().left;
			return [...chart.querySelectorAll('[data-testid="history-all-snapshot"]')].map((line) => {
				const box = line.getBoundingClientRect();
				return box.left + box.width / 2 - left;
			});
		});
	}

	/** The indexes, oldest first, of the snapshot lines that the guide line stands on, within 1px. */
	async snapshotsUnderGuide(): Promise<number[]> {
		await waitForTransitions(this.stackChart);
		return this.stackChart.evaluate((chart) => {
			const centre = (element: Element): number => {
				const box = element.getBoundingClientRect();
				return box.left + box.width / 2;
			};
			const guide = chart.querySelector('[data-testid="history-all-guide"]');
			if (!guide) return [];
			const at = centre(guide);
			return [...chart.querySelectorAll('[data-testid="history-all-snapshot"]')].flatMap((line, index) =>
				Math.abs(centre(line) - at) <= 1 ? [index] : []
			);
		});
	}

	/** The point of the All chart at the horizontal offset, halfway down. */
	private async chartPosition(offset: number): Promise<{ x: number; y: number }> {
		const height = await this.stackChart.evaluate((chart) => chart.getBoundingClientRect().height);
		return { x: offset, y: height / 2 };
	}

	async clickChartAt(offset: number): Promise<void> {
		await this.stackChart.click({ position: await this.chartPosition(offset) });
	}

	/** Moves the pointer onto the All chart, with no click. */
	async hoverChartAt(offset: number): Promise<void> {
		await this.stackChart.hover({ position: await this.chartPosition(offset) });
	}

	/** The rendered size of each row label, row range and date of the All chart. */
	async chartTextSizes(): Promise<TextSize[]> {
		await waitForTransitions(this.stackChart);
		return this.stackChart.evaluate((chart) => {
			const hooks = ['label', 'range', 'first-date', 'last-date'].map((name) => `[data-testid="history-all-${name}"]`);
			return [...chart.querySelectorAll<SVGElement>(hooks.join(','))].map((element) => {
				// A tspan has no matrix of its own, so the scale comes from its text element.
				const matrix = (element.closest('text') as SVGTextElement).getScreenCTM() as DOMMatrix;
				return {
					hook: element.dataset.testid as string,
					size: parseFloat(getComputedStyle(element).fontSize) * matrix.a,
				};
			});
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
