import type { Locator } from '@playwright/test';
import { expect } from './expect';

export const oneSnapshotLine = 'No changes from BGG since this game was added. The charts show after the first change.';

export interface ChangeMark {
	text: string;
	tone: 'better' | 'worse';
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
	weight: string;
	ratingCount: string;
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
