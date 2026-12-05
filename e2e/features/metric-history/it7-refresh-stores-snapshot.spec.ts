import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { expectSnapshotRow, oneSnapshotLine } from '../../fixtures/metricHistory';
import type { MockBgg } from '../../fixtures/mockBgg';
import { CollectionPage } from '../../pages/CollectionPage';
import { HistoryPanel } from '../../pages/HistoryPanel';

const minus = '−';
const newDescription = 'A longer story about island trade.';
const tableColumns = ['Date', 'Status', 'Rating', 'Weight', 'Ratings', 'Rank'];

async function seedSentCatan(page: Page, request: APIRequestContext): Promise<CollectionPage> {
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedSentGame(collection, request, 'catan', 'Catan');
	return collection;
}

/** Catan sent, and then BGG has a better rating and rank for it. */
async function seedBetterCatan(page: Page, request: APIRequestContext, mockBgg: MockBgg): Promise<CollectionPage> {
	const collection = await seedSentCatan(page, request);
	await mockBgg.setGameMetrics(catanBggId, { rating: 7.3, rank: 509 });
	return collection;
}

async function openCatanHistory(collection: CollectionPage, history: HistoryPanel): Promise<void> {
	await collection.openInfo('Catan');
	await history.open();
}

test.describe('Metric history — a refresh that changes a metric stores a snapshot', { tag: ['@74IT7'] }, () => {
	test('S1 — a better rating and rank are listed first with better marks', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedBetterCatan(page, request, mockBgg);
		const history = new HistoryPanel(page);

		await runRefresh(jobsDashboard);
		await collection.reload();
		await openCatanHistory(collection, history);

		await expect(history.snapshotsTitle).toHaveText('Snapshots (2)');
		await expect(history.columns).toHaveText(tableColumns);
		await expect(history.rows).toHaveCount(2);
		await expectSnapshotRow(history.rows.nth(0), {
			date: await history.today(),
			added: false,
			rating: {
				value: '7.3',
				mark: { text: '+0.2', tone: 'better', title: 'Up 0.2 from the snapshot before' },
			},
			weight: '2.3',
			ratingCount: '52.9k',
			rank: {
				value: '#509',
				mark: { text: '▲ 3', tone: 'better', title: 'Up 3 places from the snapshot before' },
			},
		});
		await expectSnapshotRow(history.rows.nth(1), {
			date: await history.today(),
			added: true,
			rating: '7.1',
			weight: '2.3',
			ratingCount: '52.9k',
			rank: '#512',
		});
		await expect(history.chartNames).toHaveText(['Rating', 'Weight', 'Ratings', 'Rank']);
		for (const name of ['Rating', 'Weight', 'Ratings', 'Rank']) {
			await expect(history.chartImage(name)).toBeVisible();
		}
		await expect(history.trendMessage).toBeHidden();
	});

	test('S2 — a worse rating and rank get worse marks', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedSentCatan(page, request);
		await mockBgg.setGameMetrics(catanBggId, { rating: 7.0, rank: 515 });
		const history = new HistoryPanel(page);

		await runRefresh(jobsDashboard);
		await collection.reload();
		await openCatanHistory(collection, history);

		await expect(history.snapshotsTitle).toHaveText('Snapshots (2)');
		await expect(history.rows).toHaveCount(2);
		await expectSnapshotRow(history.rows.nth(0), {
			date: await history.today(),
			added: false,
			rating: {
				value: '7.0',
				mark: { text: `${minus}0.1`, tone: 'worse', title: 'Down 0.1 from the snapshot before' },
			},
			weight: '2.3',
			ratingCount: '52.9k',
			rank: {
				value: '#515',
				mark: { text: '▼ 3', tone: 'worse', title: 'Down 3 places from the snapshot before' },
			},
		});
		await expectSnapshotRow(history.rows.nth(1), {
			date: await history.today(),
			added: true,
			rating: '7.1',
			weight: '2.3',
			ratingCount: '52.9k',
			rank: '#512',
		});
	});

	test('S3 — a refresh that changes only the description stores no snapshot', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedSentCatan(page, request);
		await mockBgg.setGameMetrics(catanBggId, { description: newDescription });
		const history = new HistoryPanel(page);

		await runRefresh(jobsDashboard);
		await collection.reload();
		await collection.openInfo('Catan');
		await expect(collection.infoPanel.locator('.info-description-box')).toHaveText(newDescription);
		await history.open();

		await expect(history.snapshotsTitle).toHaveText('Snapshots (1)');
		await expect(history.rows).toHaveCount(1);
		await expectSnapshotRow(history.rows.nth(0), {
			date: await history.today(),
			added: true,
			rating: '7.1',
			weight: '2.3',
			ratingCount: '52.9k',
			rank: '#512',
		});
		await expect(history.trendMessage).toHaveText(oneSnapshotLine);
		await expect(history.charts.filter({ visible: true })).toHaveCount(0);
	});

	test('S4 — the history survives a reload and a second opening', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedBetterCatan(page, request, mockBgg);
		const history = new HistoryPanel(page);
		const expectNewValuesFirst = async (): Promise<void> => {
			await expect(history.snapshotsTitle).toHaveText('Snapshots (2)');
			await expect(history.rows.nth(0).locator('td').nth(2)).toContainText('7.3');
			await expect(history.rows.nth(0).locator('td').nth(5)).toContainText('#509');
		};

		await runRefresh(jobsDashboard);
		await collection.reload();
		await openCatanHistory(collection, history);
		await expect(history.snapshotsTitle).toHaveText('Snapshots (2)');

		await history.infoTab.click();
		await expect(collection.infoPanel).toBeVisible();
		await expect(history.panel).toBeHidden();
		await history.open();
		await expect(collection.infoPanel).toBeHidden();
		await expectNewValuesFirst();

		await collection.closeModal();
		await collection.reload();
		await openCatanHistory(collection, history);
		await expectNewValuesFirst();
	});
});
