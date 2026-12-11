import { type Locator } from '@playwright/test';
import { waitForTransitions } from '../fixtures/geometry';
import { expect } from '../fixtures/expect';

export interface Edges {
	left: number;
	right: number;
}

export interface CellLayout {
	/** The computed top, right, bottom and left padding. */
	padding: string;
	label: Edges | null;
	value: Edges | null;
	addedBadge: Edges | null;
	slotCount: number;
	slot: Edges | null;
	/** The left edge of the content box of the cell. */
	contentLeft: number;
	slotText: string;
	markCount: number;
	/** The change mark inside the slot. */
	mark: Edges | null;
	markText: string;
}

export interface TableLayout {
	headings: CellLayout[];
	rows: CellLayout[][];
}

/** The snapshot table of the History section. */
export class SnapshotTable {
	readonly headings: Locator;
	readonly rows: Locator;

	constructor(private readonly table: Locator) {
		this.headings = table.locator('thead th');
		this.rows = table.locator('tbody tr');
	}

	cell(row: number, column: number): Locator {
		return this.rows.nth(row).locator('td').nth(column);
	}

	/** Reads the boxes and the padding of every heading and body cell at one moment, with the fonts loaded. */
	async layout(): Promise<TableLayout> {
		await expect(this.table).toBeVisible();
		await waitForTransitions(this.table);
		return this.table.evaluate((table) => {
			const edges = (element: Element | null) => {
				if (!element) return null;
				const box = element.getBoundingClientRect();
				return { left: box.left, right: box.right };
			};
			const read = (cell: Element) => {
				const style = getComputedStyle(cell);
				const slot = cell.querySelector('[data-testid="history-slot"]');
				const mark = slot?.querySelector('[data-testid="history-mark"]') ?? null;
				return {
					padding: [style.paddingTop, style.paddingRight, style.paddingBottom, style.paddingLeft].join(' '),
					label: edges(cell.querySelector('[data-testid="history-col-label"]')),
					value: edges(cell.querySelector('[data-testid="history-value"]')),
					addedBadge: edges(cell.querySelector('[data-testid="history-added"]')),
					slotCount: cell.querySelectorAll('[data-testid="history-slot"]').length,
					slot: edges(slot),
					contentLeft:
						cell.getBoundingClientRect().left + parseFloat(style.borderLeftWidth) + parseFloat(style.paddingLeft),
					slotText: slot?.textContent?.trim() ?? '',
					markCount: cell.querySelectorAll('[data-testid="history-mark"]').length,
					mark: edges(mark),
					markText: mark?.textContent?.trim() ?? '',
				};
			};
			return {
				headings: [...table.querySelectorAll('thead th')].map(read),
				rows: [...table.querySelectorAll('tbody tr')].map((row) => [...row.querySelectorAll('td')].map(read)),
			};
		});
	}
}
