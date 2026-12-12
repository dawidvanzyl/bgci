import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import {
	catanBggId,
	catanSeafarersName,
	openCatanExpansions,
	seafarersBggId,
	seedSentExpansion,
	seedSentGame,
} from '../../fixtures/bggSeeds';
import {
	expectLeftInHeadingCell,
	expectLeftUnderHeading,
	expectMarkSlots,
	expectSamePadding,
	expectValuesUnderHeadings,
} from '../../fixtures/snapshotLayout';
import { CollectionPage } from '../../pages/CollectionPage';
import { HistoryPanel } from '../../pages/HistoryPanel';
import { SnapshotTable } from '../../pages/SnapshotTable';

const column = { date: 0, status: 1, rating: 2, weight: 3, ratingCount: 4, rank: 5 };

test.describe('History section — values line up under their headings', { tag: ['@155IT2'] }, () => {
	test('S1 — base game: values line up under the heading text, with and without marks', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await mockBgg.setGameMetrics(catanBggId, { rating: 7.3, rank: 509 });
		await runRefresh(jobsDashboard);
		await collection.reload();
		const history = new HistoryPanel(page);

		await collection.openInfo('Catan');
		await expect(history.columns).toHaveText(['Date', '', 'Rating', 'Weight', 'Ratings', 'Rank']);
		await expect(history.rows).toHaveCount(2);
		const layout = await new SnapshotTable(history.table).layout();

		expectValuesUnderHeadings(layout, [column.rating, column.weight, column.ratingCount, column.rank]);
		expectMarkSlots(layout, column.rating, ['+0.2', null]);
		expectMarkSlots(layout, column.rank, ['▲ 3', null]);
		expectMarkSlots(layout, column.weight, [null, null]);
		expectMarkSlots(layout, column.ratingCount, [null, null]);
		for (const [row, cells] of layout.rows.entries()) {
			expectLeftUnderHeading(layout, column.date, cells[column.date].value, `the date of row ${row}`);
		}
		expectLeftInHeadingCell(layout, column.status, layout.rows[1][column.status].addedBadge, 'the Added badge');
		expectSamePadding(layout);
	});

	test('S2 — expansion table: the same alignment without Rank', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await seedSentExpansion(collection, request, catanSeafarersName);
		await mockBgg.setGameMetrics(seafarersBggId, { rating: 7.6 });
		await runRefresh(jobsDashboard);
		await collection.backToShelf();
		await collection.reload();
		const history = new HistoryPanel(page);

		await openCatanExpansions(collection);
		await collection.gamePage.openOwnedExpansion(catanSeafarersName);
		await expect(history.columns).toHaveText(['Date', '', 'Rating', 'Weight', 'Ratings']);
		await expect(history.rows).toHaveCount(2);
		const layout = await new SnapshotTable(history.table).layout();

		expectValuesUnderHeadings(layout, [column.rating, column.weight, column.ratingCount]);
		expectMarkSlots(layout, column.rating, ['+0.2', null]);
	});
});
