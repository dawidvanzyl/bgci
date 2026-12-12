import type { APIRequestContext, Locator, Page } from '@playwright/test';
import { GamePage } from '../pages/GamePage';
import { HistoryPanel } from '../pages/HistoryPanel';
import type { JobsDashboardPage } from '../pages/JobsDashboardPage';
import { runRefresh } from './bggRefresh';
import { catanBggId, catanSeafarersName, seafarersBggId, waitForBggStatus } from './bggSeeds';
import { expect } from './expect';
import type { MockBgg } from './mockBgg';
import { addFromBggByApi } from './shelfSeeds';

export const oneSnapshotLine = 'No changes from BGG since this game was added. The charts show after the first change.';

export interface ChangeMark {
	text: string;
	tone: 'better' | 'worse' | 'neutral';
	title: string;
}

export interface ExpectedValue {
	value: string;
	mark: ChangeMark;
}

/** A cell with a plain string shows that value and no change mark. */
export type ExpectedCell = string | ExpectedValue;

export interface ExpectedSnapshot {
	/** The date that the row must show. */
	date: string;
	added: boolean;
	rating: ExpectedCell;
	weight: ExpectedCell;
	ratingCount: ExpectedCell;
	/** Absent in the table of an expansion, which has no Rank column. */
	rank?: ExpectedCell;
}

const escapeRegExp = (text: string): string => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/** The text of an element that holds the parts in order, with any space between and around them. */
export const inOrder = (...parts: string[]): RegExp => new RegExp(`^\\s*${parts.map(escapeRegExp).join('\\s*')}\\s*$`);

async function expectCell(cell: Locator, expected: ExpectedCell): Promise<void> {
	const mark = cell.getByTestId('history-mark');
	if (typeof expected === 'string') {
		await expect(cell).toHaveText(expected);
		await expect(mark).toHaveCount(0);
		return;
	}
	await expect(cell).toHaveText(inOrder(expected.value, expected.mark.text));
	await expect(mark).toHaveText(expected.mark.text);
	await expect(mark).toHaveAttribute('data-tone', expected.mark.tone);
	await expect(mark).toHaveAttribute('title', expected.mark.title);
}

/** Checks every cell of one row of a snapshot table. */
export async function expectSnapshotRow(row: Locator, expected: ExpectedSnapshot): Promise<void> {
	const cells = row.locator('td');
	await expect(cells).toHaveCount(expected.rank === undefined ? 5 : 6);
	await expect(cells.nth(0)).toHaveText(expected.date);
	const status = cells.nth(1);
	const added = status.getByTestId('history-added');
	if (expected.added) {
		await expect(status).toHaveText('Added');
		await expect(added).toHaveText('Added');
	} else {
		await expect(status).toHaveText('');
		await expect(added).toHaveCount(0);
	}
	await expectCell(cells.nth(2), expected.rating);
	await expectCell(cells.nth(3), expected.weight);
	await expectCell(cells.nth(4), expected.ratingCount);
	if (expected.rank !== undefined) {
		await expectCell(cells.nth(5), expected.rank);
	}
}

/**
 * Catan: Seafarers with three snapshots of today, and its page open. BGG leaves Catan out, so Catan stays due and each
 * refresh run reads its expansion again. Each run gets a new weight.
 */
export async function openSeafarersWithThreeSnapshots(
	page: Page,
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<HistoryPanel> {
	const catan = await addFromBggByApi(request, catanBggId);
	await waitForBggStatus(request, 'Catan', 'sent');
	const seafarers = await addFromBggByApi(request, seafarersBggId, catan);
	await waitForBggStatus(request, catanSeafarersName, 'sent');
	await mockBgg.omitFromThing(catanBggId);
	await mockBgg.setGameMetrics(seafarersBggId, { weight: 2.6 });
	await runRefresh(dashboard);
	await mockBgg.setGameMetrics(seafarersBggId, { weight: 2.8 });
	await runRefresh(dashboard, 2);
	await expect
		.poll(async () => ((await (await request.get(`/api/games/${seafarers}/history`)).json()) as unknown[]).length)
		.toBe(3);
	await new GamePage(page).goto(seafarers);
	return new HistoryPanel(page);
}

/** The chart of one metric over today, with one point for each value, oldest first. */
export async function expectMetricChart(history: HistoryPanel, name: string, values: string[]): Promise<void> {
	const today = await history.today();
	await expect(
		history.chart.getByRole('img', { name: `${name} from ${today} to ${today}`, exact: true })
	).toBeVisible();
	await expect(history.pointTitles).toHaveText(values.map((value) => `${today}: ${value}`));
}

/** The positions of the three snapshots of Seafarers on the time axis, oldest first. */
export const snapshot = { first: 0, middle: 1, latest: 2 };

/** The guide line of the All chart stands on that snapshot and on no other. */
export async function expectGuideAt(history: HistoryPanel, index: number): Promise<void> {
	await expect(history.snapshotLines).toHaveCount(3);
	await expect
		.poll(() => history.snapshotsUnderGuide(), { message: 'The snapshots under the guide line' })
		.toEqual([index]);
}

/** The readout of a snapshot of Seafarers. Only the weight differs between its snapshots, and the first is Added. */
export async function expectSeafarersReadout(
	history: HistoryPanel,
	weight: string,
	{ added = false }: { added?: boolean } = {}
): Promise<void> {
	const today = await history.today();
	await expect(history.readoutDate).toHaveText(added ? `${today} · Added` : today);
	await expect(history.readoutValues).toHaveText([
		inOrder('Rating', '7.4'),
		inOrder('Ratings', '18.4k'),
		inOrder('Weight', weight),
	]);
}
