import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { expectSnapshotRow, openSeafarersWithThreeSnapshots } from '../../fixtures/metricHistory';

test.describe('History marks — the weight shows a neutral change mark', { tag: ['@186IT1'] }, () => {
	test('S1 — three weights show +0.2, +0.1 and no mark, newest first', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const history = await openSeafarersWithThreeSnapshots(page, request, mockBgg, jobsDashboard);
		const today = await history.today();

		await expect(history.rows).toHaveCount(3);
		await expectSnapshotRow(history.rows.nth(0), {
			date: today,
			added: false,
			rating: '7.4',
			weight: { value: '2.8', mark: { text: '+0.2', tone: 'neutral', title: 'Up 0.2 from the snapshot before' } },
			ratingCount: '18.4k',
		});
		await expectSnapshotRow(history.rows.nth(1), {
			date: today,
			added: false,
			rating: '7.4',
			weight: { value: '2.6', mark: { text: '+0.1', tone: 'neutral', title: 'Up 0.1 from the snapshot before' } },
			ratingCount: '18.4k',
		});
		await expectSnapshotRow(history.rows.nth(2), {
			date: today,
			added: true,
			rating: '7.4',
			weight: '2.5',
			ratingCount: '18.4k',
		});
	});
});
