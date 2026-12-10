import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { catanSeafarersName } from '../../fixtures/bggSeeds';
import {
	expectGuideAt,
	expectMetricChart,
	expectSeafarersReadout,
	openSeafarersWithThreeSnapshots,
	snapshot,
} from '../../fixtures/metricHistory';
import { phoneViewport } from '../../fixtures/shelfSeeds';
import type { HistoryPanel, RowMetric } from '../../pages/HistoryPanel';

const metricNames = ['All', 'Rating', 'Weight', 'Ratings'];
const rowMetrics: RowMetric[] = ['rating', 'ratingCount', 'weight'];
const rowRanges = ['7.4 → 7.4', '18.4k → 18.4k', '2.5 → 2.8'];
const wideLabels = ['Rating · no change', 'Ratings · no change', 'Weight'];
const narrowLabels = ['Rating 7.4 → 7.4 · no change', 'Ratings 18.4k → 18.4k · no change', 'Weight 2.5 → 2.8'];
const chartName = `All metrics over time for ${catanSeafarersName}. Use the left and right arrow keys to move between snapshots.`;

async function expectRows(history: HistoryPanel, labels: string[]): Promise<void> {
	await expect(history.stackRows).toHaveCount(rowMetrics.length);
	for (const [index, metric] of rowMetrics.entries()) {
		await expect(history.stackRows.nth(index)).toHaveAttribute('data-testid', `history-all-row-${metric}`);
		await expect(history.rowLabel(metric)).toHaveText(labels[index]);
		await expect(history.rowRange(metric)).toHaveText(rowRanges[index]);
	}
}

test.describe('Game page — the History section opens with all metrics on one time axis', { tag: ['@162IT13'] }, () => {
	test('S1 — All is chosen first and shows every metric with the latest snapshot', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);

		const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, jobsDashboard);

		await expect(history.metricButtons).toHaveText(metricNames);
		await expect(history.metric('all')).toHaveAttribute('aria-pressed', 'true');
		await expect(history.metric('rating')).toHaveAttribute('aria-pressed', 'false');
		await expect(history.stackChart).toBeVisible();
		await expect(history.stackChart).toHaveRole('img');
		await expect(history.stackChart).toHaveAccessibleName(chartName);
		await expectRows(history, wideLabels);
		const today = await history.today();
		await expect(history.firstDate).toHaveText(today);
		await expect(history.lastDate).toHaveText(today);
		await expectGuideAt(history, snapshot.latest);
		await expectSeafarersReadout(history, '2.8');
		for (const metric of rowMetrics) {
			const { label, line } = await history.rowBoxes(metric);
			expect(label.right, `The ${metric} label ends left of its line`).toBeLessThanOrEqual(line.left);
		}
		await expect(history.rows).toHaveCount(3);
		const chartBox = await history.stackChart.boundingBox();
		const tableBox = await history.table.boundingBox();
		expect(tableBox!.y, 'The table is below the chart').toBeGreaterThanOrEqual(chartBox!.y + chartBox!.height);
	});

	test('S2 — phone: labels above the rows, same data', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		await page.setViewportSize(phoneViewport);

		const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, jobsDashboard);

		await expect(history.metricButtons).toHaveText(metricNames);
		await expect(history.metric('all')).toHaveAttribute('aria-pressed', 'true');
		await expectRows(history, narrowLabels);
		for (const metric of rowMetrics) {
			const { label, line } = await history.rowBoxes(metric);
			expect(label.bottom, `The ${metric} label sits above its line`).toBeLessThanOrEqual(line.top);
		}
		await expectSeafarersReadout(history, '2.8');
		await expect(history.tableToggle).toHaveText('Every snapshot · 3');
	});

	test('S3 — picking one metric and then All again', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, jobsDashboard);
		await expect(history.metric('all')).toBeVisible();

		await history.metric('rating').click();

		await expect(history.metric('rating')).toHaveAttribute('aria-pressed', 'true');
		await expectMetricChart(history, 'Rating', ['7.4', '7.4', '7.4']);

		await history.metric('all').click();

		await expect(history.metric('all')).toHaveAttribute('aria-pressed', 'true');
		await expect(history.stackRows).toHaveCount(rowMetrics.length);
		await expectGuideAt(history, snapshot.latest);
		await expectSeafarersReadout(history, '2.8');
	});

	test('S4 — the chart text keeps its true size at two widths', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		await page.setViewportSize({ width: 1280, height: 800 });
		const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, jobsDashboard);
		// Three row labels, three row ranges and the two dates.
		const trueSize = { measured: 8, outside12To13px: [] };
		const textSizes = async () => {
			const sizes = await history.chartTextSizes();
			return {
				measured: sizes.length,
				outside12To13px: sizes.filter(({ size }) => size < 11.99 || size > 13.01),
			};
		};
		await expect(history.stackRows).toHaveCount(rowMetrics.length);
		await expect.poll(textSizes, { message: 'Chart text sizes at 1280px' }).toEqual(trueSize);

		await page.setViewportSize({ width: 760, height: 800 });

		await expect.poll(textSizes, { message: 'Chart text sizes at 760px' }).toEqual(trueSize);
	});
});
