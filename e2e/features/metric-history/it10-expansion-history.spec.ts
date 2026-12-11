import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import {
	catanSeafarersName,
	gameIdOf,
	openCatanExpansions,
	seafarersBggId,
	seedSentExpansion,
	seedSentGame,
} from '../../fixtures/bggSeeds';
import { expectSnapshotRow, oneSnapshotLine } from '../../fixtures/metricHistory';
import { addByHand } from '../../fixtures/shelfSeeds';
import { CollectionPage } from '../../pages/CollectionPage';
import { HistoryPanel } from '../../pages/HistoryPanel';

const handExpansionName = 'Kitchen Table Extra';
const tableColumns = ['Date', '', 'Rating', 'Weight', 'Ratings'];

/** Catan and its expansion Seafarers, both from BGG. The page is reloaded and the Shelf shows. */
async function seedCatanWithSeafarers(page: Page, request: APIRequestContext): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	await seedSentExpansion(collection, request, catanSeafarersName);
	await collection.backToShelf();
	await collection.reload();
	return collection;
}

async function openSeafarersPage(collection: CollectionPage): Promise<void> {
	await openCatanExpansions(collection);
	await collection.gamePage.openOwnedExpansion(catanSeafarersName);
}

test.describe('Metric history — an expansion from BGG shows its history on its page', { tag: ['@74IT10'] }, () => {
	test('S1 — the page of a just-added expansion has a table without Rank', async ({ page, request }) => {
		const collection = await seedCatanWithSeafarers(page, request);
		const history = new HistoryPanel(page);

		await openSeafarersPage(collection);

		await expect(history.oneSnapshotLine).toHaveText(oneSnapshotLine);
		await expect(history.columns).toHaveText(tableColumns);
		await expect(history.rows).toHaveCount(1);
		await expectSnapshotRow(history.rows.nth(0), {
			date: await history.today(),
			added: true,
			rating: '7.4',
			weight: '2.5',
			ratingCount: '18.4k',
		});
		await expect(history.charts.filter({ visible: true })).toHaveCount(0);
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
		await openSeafarersPage(collection);

		await expect(history.columns).toHaveText(tableColumns);
		await expect(history.rows).toHaveCount(2);
		await expectSnapshotRow(history.rows.nth(0), {
			date: await history.today(),
			added: false,
			rating: {
				value: '7.6',
				mark: { text: '+0.2', tone: 'better', title: 'Up 0.2 from the snapshot before' },
			},
			weight: '2.5',
			ratingCount: '18.4k',
		});
		await expectSnapshotRow(history.rows.nth(1), {
			date: await history.today(),
			added: true,
			rating: '7.4',
			weight: '2.5',
			ratingCount: '18.4k',
		});
	});

	test('S3 — an expansion added by hand has no History section', async ({ page, request }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'catan', 'Catan');
		const id = await addByHand(request, {
			name: handExpansionName,
			parentGameId: await gameIdOf(request, 'Catan'),
		});

		await collection.gamePage.goto(id);

		await expect(collection.gamePage.heading).toHaveText(handExpansionName);
		await expect(new HistoryPanel(page).section).toBeHidden();
	});
});
