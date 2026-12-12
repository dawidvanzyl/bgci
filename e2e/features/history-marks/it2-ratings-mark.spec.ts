import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { expectSnapshotRow } from '../../fixtures/metricHistory';
import { CollectionPage } from '../../pages/CollectionPage';
import { HistoryPanel } from '../../pages/HistoryPanel';

test.describe('History marks — the rating count shows a neutral change mark', { tag: ['@186IT2'] }, () => {
	test('S1 — 1,900 more ratings show +1.9k on the newer snapshot only', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { ratingCount: 54800 });
		await runRefresh(jobsDashboard);
		await collection.reload();
		const history = new HistoryPanel(page);

		await collection.openInfo('Catan');

		const today = await history.today();
		await expect(history.rows).toHaveCount(2);
		await expectSnapshotRow(history.rows.nth(0), {
			date: today,
			added: false,
			rating: '7.1',
			weight: '2.3',
			ratingCount: {
				value: '54.8k',
				mark: { text: '+1.9k', tone: 'neutral', title: 'Up 1.9k from the snapshot before' },
			},
			rank: '#512',
		});
		await expectSnapshotRow(history.rows.nth(1), {
			date: today,
			added: true,
			rating: '7.1',
			weight: '2.3',
			ratingCount: '52.9k',
			rank: '#512',
		});
	});
});
