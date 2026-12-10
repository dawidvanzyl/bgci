import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, catanSeafarersName, seafarersBggId, waitForBggStatus } from '../../fixtures/bggSeeds';
import { expectSnapshotRow, oneSnapshotLine, type ExpectedSnapshot } from '../../fixtures/metricHistory';
import type { MockBgg } from '../../fixtures/mockBgg';
import { addFromBggByApi, phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';
import { HistoryPanel } from '../../pages/HistoryPanel';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';

const metricNames = ['Rating', 'Weight', 'Ratings'];
/** The weights of the three snapshots, newest first. */
const weightsNewestFirst = ['2.8', '2.6', '2.5'];

/**
 * Catan: Seafarers with three snapshots of today, and its page open. BGG leaves Catan out, so Catan stays due and each
 * refresh run reads its expansion again. Each run gets a new weight.
 */
async function openSeafarersWithThreeSnapshots(
	page: Page,
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<HistoryPanel> {
	const catan = await addFromBggByApi(request, catanBggId);
	await waitForBggStatus(request, 'Catan', 'sent');
	const seafarers = await addFromBggByApi(request, seafarersBggId, catan);
	await waitForBggStatus(request, catanSeafarersName, 'sent');
	await mockBgg.omitFromThing(catanBggId);
	await mockBgg.setGameMetrics(seafarersBggId, { weight: 2.6 });
	await runRefresh(dashboard);
	await mockBgg.setGameMetrics(seafarersBggId, { weight: 2.8 });
	await runRefresh(dashboard, 2);
	await expect
		.poll(async () => ((await (await request.get(`/api/games/${seafarers}/history`)).json()) as unknown[]).length)
		.toBe(3);
	await new GamePage(page).goto(seafarers);
	return new HistoryPanel(page);
}

/** The chart of the metric over today, with one point for each value, oldest first. */
async function expectChart(history: HistoryPanel, name: string, values: string[]): Promise<void> {
	const today = await history.today();
	await expect(
		history.chart.getByRole('img', { name: `${name} from ${today} to ${today}`, exact: true })
	).toBeVisible();
	await expect(history.pointTitles).toHaveText(values.map((value) => `${today}: ${value}`));
}

/** Three rows, newest first. Only the oldest one is marked as added. */
async function expectThreeRows(history: HistoryPanel): Promise<void> {
	const today = await history.today();
	await expect(history.rows).toHaveCount(3);
	for (const [index, weight] of weightsNewestFirst.entries()) {
		const expected: ExpectedSnapshot = {
			date: today,
			added: index === weightsNewestFirst.length - 1,
			rating: '7.4',
			weight,
			ratingCount: '18.4k',
		};
		await expectSnapshotRow(history.rows.nth(index), expected);
	}
}

test.describe('Game page — the History section shows one metric over the snapshots', { tag: ['@162IT12'] }, () => {
	test('S1 — Weight shows the weight chart over three snapshots and the table', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, jobsDashboard);
		await expect(history.metricButtons).toHaveText(metricNames);

		await history.metric('weight').click();

		await expect(history.metric('weight')).toHaveAttribute('aria-pressed', 'true');
		await expect(history.metric('rating')).toHaveAttribute('aria-pressed', 'false');
		await expectChart(history, 'Weight', ['2.5', '2.6', '2.8']);
		await expect(history.columns).toHaveText(['Date', '', 'Rating', 'Weight', 'Ratings']);
		await expectThreeRows(history);
	});

	test('S2 — switching back to Rating changes the chart and keeps the table', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, jobsDashboard);
		await expect(history.metricButtons).toHaveText(metricNames);
		await history.metric('weight').click();

		await history.metric('rating').click();

		await expect(history.metric('rating')).toHaveAttribute('aria-pressed', 'true');
		await expectChart(history, 'Rating', ['7.4', '7.4', '7.4']);
		await expectThreeRows(history);
	});

	test('S3 — phone: Weight in the phone switch, and the table folded away', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		await page.setViewportSize(phoneViewport);
		const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, jobsDashboard);
		await expect(history.metricButtons).toHaveText(metricNames);

		await history.metric('weight').click();

		await expectChart(history, 'Weight', ['2.5', '2.6', '2.8']);
		await expect(history.tableToggle).toHaveText('Every snapshot · 3');
		await expect(history.table).toBeHidden();

		await history.tableToggle.click();

		await expect(history.table).toBeVisible();
		await expectThreeRows(history);
	});

	test('S4 — one snapshot hides the switch and shows the line', async ({ page, request }) => {
		const catan = await addFromBggByApi(request, catanBggId);
		await waitForBggStatus(request, 'Catan', 'sent');
		const history = new HistoryPanel(page);

		await new GamePage(page).goto(catan);

		await expect(history.oneSnapshotLine).toHaveText(oneSnapshotLine);
		await expect(history.metricButtons).toHaveCount(0);
		await expect(history.columns).toHaveText(['Date', '', 'Rating', 'Weight', 'Ratings', 'Rank']);
		await expect(history.rows).toHaveCount(1);
		await expectSnapshotRow(history.rows.nth(0), {
			date: await history.today(),
			added: true,
			rating: '7.1',
			weight: '2.3',
			ratingCount: '52.9k',
			rank: '#512',
		});
	});
});
