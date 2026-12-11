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

/** The page of Seafarers with the latest snapshot selected and the All chart focused, with no click or pointer move. */
async function focusAllChart(
	page: Page,
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<HistoryPanel> {
	const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, dashboard);
	await expect(history.metric('all')).toHaveAttribute('aria-pressed', 'true');
	await expectGuideAt(history, snapshot.latest);
	await expectSeafarersReadout(history, '2.8');
	await history.stackChart.focus();
	await expect(history.stackChart).toBeFocused();
	return history;
}

test.describe('Game page — the arrow keys move between snapshots on the All chart', { tag: ['@162IT15'] }, () => {
	test('S1 — the left arrow moves to the snapshot before', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await focusAllChart(page, request, mockBgg, jobsDashboard);

		await page.keyboard.press('ArrowLeft');

		await expectGuideAt(history, snapshot.middle);
		await expectSeafarersReadout(history, '2.6');
		await expect(history.stackChart).toBeFocused();
	});

	test('S2 — the left arrow stops at the first snapshot', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await focusAllChart(page, request, mockBgg, jobsDashboard);

		await page.keyboard.press('ArrowLeft');
		await page.keyboard.press('ArrowLeft');

		await expectGuideAt(history, snapshot.first);
		await expectSeafarersReadout(history, '2.5', { added: true });

		await page.keyboard.press('ArrowLeft');

		await expectGuideAt(history, snapshot.first);
		await expectSeafarersReadout(history, '2.5', { added: true });
	});

	test('S3 — the right arrow moves forward and stops at the latest snapshot', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await focusAllChart(page, request, mockBgg, jobsDashboard);

		await page.keyboard.press('ArrowRight');

		await expectGuideAt(history, snapshot.latest);
		await expectSeafarersReadout(history, '2.8');

		await page.keyboard.press('ArrowLeft');
		await page.keyboard.press('ArrowRight');

		await expectGuideAt(history, snapshot.latest);
		await expectSeafarersReadout(history, '2.8');
	});
});
