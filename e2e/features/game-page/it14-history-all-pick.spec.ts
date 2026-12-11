import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import {
	expectGuideAt,
	expectSeafarersReadout,
	openSeafarersWithThreeSnapshots,
	snapshot,
} from '../../fixtures/metricHistory';
import type { MockBgg } from '../../fixtures/mockBgg';
import type { HistoryPanel } from '../../pages/HistoryPanel';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';

/** The page of Seafarers with All chosen and the latest snapshot selected. */
async function openAllAtLatest(
	page: Page,
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<HistoryPanel> {
	const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, dashboard);
	await expect(history.metric('all')).toHaveAttribute('aria-pressed', 'true');
	await expectGuideAt(history, snapshot.latest);
	return history;
}

test.describe('Game page — a snapshot is picked on the All chart', { tag: ['@162IT14'] }, () => {
	test('S1 — a click at the first snapshot picks it', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await openAllAtLatest(page, request, mockBgg, jobsDashboard);
		const offsets = await history.snapshotOffsets();

		await history.clickChartAt(offsets[snapshot.first]);

		await expectGuideAt(history, snapshot.first);
		await expectSeafarersReadout(history, '2.5', { added: true });
	});

	test('S2 — moving the pointer over a snapshot picks it', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await openAllAtLatest(page, request, mockBgg, jobsDashboard);
		const offsets = await history.snapshotOffsets();

		await history.hoverChartAt(offsets[snapshot.middle]);

		await expectGuideAt(history, snapshot.middle);
		await expectSeafarersReadout(history, '2.6');
	});

	test('S3 — a click between snapshots picks the nearest one', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await openAllAtLatest(page, request, mockBgg, jobsDashboard);
		const offsets = await history.snapshotOffsets();
		const first = offsets[snapshot.first];
		const gap = offsets[snapshot.middle] - first;
		expect(gap, 'The first and middle snapshot lines are at least 8px apart').toBeGreaterThanOrEqual(8);

		await history.clickChartAt(first + gap / 4);

		await expectGuideAt(history, snapshot.first);
		await expectSeafarersReadout(history, '2.5', { added: true });

		await history.clickChartAt(first + (gap * 3) / 4);

		await expectGuideAt(history, snapshot.middle);
		await expectSeafarersReadout(history, '2.6');
	});
});
