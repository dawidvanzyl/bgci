import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import {
	catanSeafarersName,
	openCatanExpansions,
	seafarersBggId,
	seedSentExpansion,
	seedSentGame,
} from '../../fixtures/bggSeeds';
import { expectSnapshotRow, inOrder } from '../../fixtures/metricHistory';
import { CollectionPage } from '../../pages/CollectionPage';
import { ExpansionHistory } from '../../pages/ExpansionHistory';
import { HistoryPanel } from '../../pages/HistoryPanel';

const handExpansionName = 'Kitchen Table Extra';
const tableColumns = ['Date', 'Status', 'Rating', 'Weight', 'Ratings'];
const expanded = /\bis-expanded\b/;

/** The label of the History line. The toggle inside the line adds its arrow to the text. */
const lineText = (count: string, date: string): RegExp => inOrder('History', '·', `${count}, last change ${date}`, '▼');

/** Catan and its expansion Seafarers, both from BGG. The page is reloaded and no dialog is open. */
async function seedCatanWithSeafarers(page: Page, request: APIRequestContext): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentExpansion(collection, request, catanSeafarersName);
	await collection.reload();
	return collection;
}

async function expandSeafarers(collection: CollectionPage): Promise<ExpansionHistory> {
	await openCatanExpansions(collection);
	const seafarers = new ExpansionHistory(collection.ownedExpansionRow(catanSeafarersName));
	await seafarers.expand();
	await expect(seafarers.row).toHaveClass(expanded);
	return seafarers;
}

test.describe('Metric history — an expansion from BGG shows its history in its row', { tag: ['@74IT10'] }, () => {
	test('S1 — the History line of a just-added expansion opens a table without Rank', async ({ page, request }) => {
		const collection = await seedCatanWithSeafarers(page, request);
		const history = new HistoryPanel(page);

		const seafarers = await expandSeafarers(collection);

		await expect(seafarers.line).toHaveText(lineText('1 snapshot', await history.today()));
		await expect(seafarers.table).toBeHidden();
		const description = await collection.box(seafarers.description);
		const closedLine = await collection.box(seafarers.line);
		const link = await collection.box(seafarers.bggLink);
		expect(closedLine.top, 'the line is below the description').toBeGreaterThanOrEqual(description.bottom - 1);
		expect(link.top, 'the BGG link is below the line').toBeGreaterThanOrEqual(closedLine.bottom - 1);

		await seafarers.line.click();

		await expect(seafarers.table).toBeVisible();
		const openLine = await collection.box(seafarers.line);
		const table = await collection.box(seafarers.table);
		expect(table.top, 'the table is under the line').toBeGreaterThanOrEqual(openLine.bottom - 1);
		await expect(seafarers.columns).toHaveText(tableColumns);
		await expect(seafarers.rows).toHaveCount(1);
		await expectSnapshotRow(seafarers.rows.nth(0), {
			date: await history.today(),
			added: true,
			rating: '7.4',
			weight: '2.5',
			ratingCount: '18.4k',
		});
		await expect(seafarers.charts).toHaveCount(0);
		await expect(seafarers.row).toHaveClass(expanded);

		await seafarers.rows.nth(0).locator('td').nth(2).click();

		await expect(seafarers.table).toBeVisible();
		await expect(seafarers.row).toHaveClass(expanded);

		await seafarers.line.click();

		await expect(seafarers.table).toBeHidden();
		await expect(seafarers.row).toHaveClass(expanded);
	});

	test("S2 — after a refresh changes the expansion's rating, its table lists the new values first", async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedCatanWithSeafarers(page, request);
		await mockBgg.setGameMetrics(seafarersBggId, { rating: 7.6 });
		const history = new HistoryPanel(page);

		await runRefresh(jobsDashboard);
		await collection.reload();
		const seafarers = await expandSeafarers(collection);

		await expect(seafarers.line).toHaveText(lineText('2 snapshots', await history.today()));
		await seafarers.line.click();

		await expect(seafarers.columns).toHaveText(tableColumns);
		await expect(seafarers.rows).toHaveCount(2);
		await expectSnapshotRow(seafarers.rows.nth(0), {
			date: await history.today(),
			added: false,
			rating: {
				value: '7.6',
				mark: { text: '+0.2', tone: 'better', title: 'Up 0.2 from the snapshot before' },
			},
			weight: '2.5',
			ratingCount: '18.4k',
		});
		await expectSnapshotRow(seafarers.rows.nth(1), {
			date: await history.today(),
			added: true,
			rating: '7.4',
			weight: '2.5',
			ratingCount: '18.4k',
		});
	});

	test('S3 — an expansion added by hand has no History line', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		await openCatanExpansions(collection);
		await collection.addManualExpansion(handExpansionName);
		const extra = new ExpansionHistory(collection.ownedExpansionRow(handExpansionName));

		await extra.expand();

		await expect(extra.row).toHaveClass(expanded);
		await expect(extra.line).toBeHidden();
		await expect(extra.table).toBeHidden();
		await expect(extra.row).not.toContainText(/history/i, { useInnerText: true });
	});
});
