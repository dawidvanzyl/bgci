import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { catanBggId, waitForBggStatus } from '../../fixtures/bggSeeds';
import {
	expectMetricChart,
	expectSnapshotRow,
	oneSnapshotLine,
	openSeafarersWithThreeSnapshots,
	type ExpectedCell,
	type ExpectedSnapshot,
} from '../../fixtures/metricHistory';
import { addFromBggByApi, phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';
import { HistoryPanel } from '../../pages/HistoryPanel';

const metricNames = ['All', 'Rating', 'Weight', 'Ratings'];
/** The weight cells of the three snapshots, newest first, each with its neutral change mark. */
const weightsNewestFirst: ExpectedCell[] = [
	{ value: '2.8', mark: { text: '+0.2', tone: 'neutral', title: 'Up 0.2 from the snapshot before' } },
	{ value: '2.6', mark: { text: '+0.1', tone: 'neutral', title: 'Up 0.1 from the snapshot before' } },
	'2.5',
];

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
		await expectMetricChart(history, 'Weight', ['2.5', '2.6', '2.8']);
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
		await expectMetricChart(history, 'Rating', ['7.4', '7.4', '7.4']);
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

		await expectMetricChart(history, 'Weight', ['2.5', '2.6', '2.8']);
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
