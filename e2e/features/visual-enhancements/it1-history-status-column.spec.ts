import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import {
	catanBggId,
	catanSeafarersName,
	openCatanExpansions,
	seedSentExpansion,
	seedSentGame,
} from '../../fixtures/bggSeeds';
import { CollectionPage } from '../../pages/CollectionPage';
import { ExpansionHistory } from '../../pages/ExpansionHistory';
import { HistoryPanel } from '../../pages/HistoryPanel';
import { SnapshotTable } from '../../pages/SnapshotTable';

const columns = ['Date', 'Status', 'Rating', 'Weight', 'Ratings', 'Rank'];
const expansionColumns = ['Date', 'Status', 'Rating', 'Weight', 'Ratings'];

/** The row has its date alone in the Date cell and the Added badge alone in the Status cell. */
async function expectFirstSnapshot(table: SnapshotTable, row: number, date: string): Promise<void> {
	await expect(table.cell(row, 0)).toHaveText(date);
	await expect(table.cell(row, 0).getByTestId('history-value')).toHaveText(date);
	await expect(table.cell(row, 1)).toHaveText('Added');
	await expect(table.cell(row, 1).getByTestId('history-added')).toHaveCount(1);
	await expect(table.cell(row, 1).getByTestId('history-added')).toHaveText('Added');
}

/** The cells after Date and Status hold the values, each in its own cell. */
async function expectValues(table: SnapshotTable, row: number, values: string[]): Promise<void> {
	for (const [index, value] of values.entries()) {
		await expect(table.cell(row, index + 2).getByTestId('history-value')).toHaveText(value);
	}
}

test.describe('History tab — the snapshot table has a Status column', { tag: ['@155IT1'] }, () => {
	test('S1 — one snapshot: Added moves from Date to Status', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		const history = new HistoryPanel(page);
		const table = new SnapshotTable(history.table);

		await collection.openInfo('Catan');
		await history.open();

		await expect(history.columns).toHaveText(columns);
		await expect(history.rows).toHaveCount(1);
		await expectFirstSnapshot(table, 0, await history.today());
		await expectValues(table, 0, ['7.1', '2.3', '52.9k', '#512']);
	});

	test('S2 — several snapshots: only the oldest row has Added', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 7.3, rank: 509 });
		await runRefresh(jobsDashboard);
		await collection.reload();
		const history = new HistoryPanel(page);
		const table = new SnapshotTable(history.table);

		await collection.openInfo('Catan');
		await history.open();

		await expect(history.columns).toHaveText(columns);
		await expect(history.rows).toHaveCount(2);
		const today = await history.today();
		await expect(table.cell(0, 0)).toHaveText(today);
		await expect(table.cell(0, 1)).toHaveText('');
		await expect(table.cell(0, 1).locator('.badge')).toHaveCount(0);
		await expectFirstSnapshot(table, 1, today);
	});

	test('S3 — the expansion history has the same Status column, without Rank', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await seedSentExpansion(collection, request, catanSeafarersName);
		await collection.reload();
		const history = new HistoryPanel(page);

		await openCatanExpansions(collection);
		const seafarers = new ExpansionHistory(collection.ownedExpansionRow(catanSeafarersName));
		await seafarers.expand();
		await seafarers.line.click();
		const table = new SnapshotTable(seafarers.table);

		await expect(seafarers.columns).toHaveText(expansionColumns);
		await expect(seafarers.rows).toHaveCount(1);
		await expectFirstSnapshot(table, 0, await history.today());
		await expectValues(table, 0, ['7.4', '2.5', '18.4k']);
	});
});
