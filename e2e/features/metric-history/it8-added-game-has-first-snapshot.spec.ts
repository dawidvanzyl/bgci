import { expect, test } from '../../fixtures/base';
import { catanItem, importBySync, seedSentGame } from '../../fixtures/bggSeeds';
import { expectSnapshotRow, oneSnapshotLine } from '../../fixtures/metricHistory';
import { CollectionPage } from '../../pages/CollectionPage';
import { HistoryPanel } from '../../pages/HistoryPanel';

async function expectTheAddRowWithoutCharts(history: HistoryPanel): Promise<void> {
	await expect(history.rows).toHaveCount(1);
	await expectSnapshotRow(history.rows.nth(0), {
		date: await history.today(),
		added: true,
		rating: '7.1',
		weight: '2.3',
		ratingCount: '52.9k',
		rank: '#512',
	});
	await expect(history.trendTitle).toHaveText('Trend');
	await expect(history.trendMessage).toHaveText(oneSnapshotLine);
	await expect(history.charts.filter({ visible: true })).toHaveCount(0);
}

test.describe('Metric history — a game just added from BGG has its first snapshot', { tag: ['@74IT8'] }, () => {
	test('S1 — a game just added from a BGG search', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		const history = new HistoryPanel(page);

		await collection.openInfo('Catan');
		await expect(history.tabs).toHaveText(['Info', 'Expansions', 'History']);
		await history.open();

		await expect(history.snapshotsTitle).toHaveText('Snapshots (1)');
		await expectTheAddRowWithoutCharts(history);
	});

	test('S2 — a game imported by the membership sync also has its first snapshot', async ({ page, mockBgg }) => {
		await mockBgg.setCollection([catanItem]);
		const collection = new CollectionPage(page);
		await collection.goto();
		await importBySync(collection, 'Catan');
		const history = new HistoryPanel(page);

		await collection.openInfo('Catan');
		await history.open();

		await expect(history.snapshotsTitle).toHaveText('Snapshots (1)');
		await expectTheAddRowWithoutCharts(history);
	});
});
