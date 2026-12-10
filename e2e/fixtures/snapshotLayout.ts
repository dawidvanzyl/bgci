import type { Edges, TableLayout } from '../pages/SnapshotTable';
import { expect } from './expect';

function edgesOf(edges: Edges | null, what: string): Edges {
	expect(edges, `${what} is in the table`).not.toBeNull();
	return edges as Edges;
}

function expectSameEdge(actual: number, expected: number, what: string): void {
	expect(Math.abs(actual - expected), `${what}: ${actual}px against ${expected}px`).toBeLessThanOrEqual(1);
}

/** In each column, the right edge of every value is at the right edge of the heading text. */
export function expectValuesUnderHeadings(layout: TableLayout, columns: number[]): void {
	for (const column of columns) {
		const label = edgesOf(layout.headings[column].label, `The heading text of column ${column}`);
		for (const [row, cells] of layout.rows.entries()) {
			const value = edgesOf(cells[column].value, `The value of row ${row}, column ${column}`);
			expectSameEdge(value.right, label.right, `Right edge of row ${row}, column ${column}`);
		}
	}
}

/**
 * The heading and every cell of the column have one slot at the same left edge, right of the value. Each row holds the
 * given mark in its slot, or an empty slot for `null`.
 */
export function expectMarkSlots(layout: TableLayout, column: number, marks: (string | null)[]): void {
	const heading = layout.headings[column];
	expect(heading.slotCount, `Slots of the heading of column ${column}`).toBe(1);
	expect(heading.slotText, `The slot of the heading of column ${column} is empty`).toBe('');
	const headingSlot = edgesOf(heading.slot, `The heading slot of column ${column}`);
	expect(layout.rows).toHaveLength(marks.length);
	for (const [row, expected] of marks.entries()) {
		const cell = layout.rows[row][column];
		const where = `row ${row}, column ${column}`;
		expect(cell.slotCount, `Slots of ${where}`).toBe(1);
		const slot = edgesOf(cell.slot, `The slot of ${where}`);
		const value = edgesOf(cell.value, `The value of ${where}`);
		expectSameEdge(slot.left, headingSlot.left, `Left edge of the slot of ${where}`);
		expect(slot.left - value.right, `Gap between value and slot of ${where}`).toBeGreaterThanOrEqual(4);
		expect(cell.markCount, `Marks of ${where}`).toBe(expected === null ? 0 : 1);
		expect(cell.slotText, `Text of the slot of ${where}`).toBe(expected ?? '');
		expect(cell.markText, `Text of the mark of ${where}`).toBe(expected ?? '');
		if (expected !== null) {
			const mark = edgesOf(cell.mark, `The mark of ${where}`);
			expectSameEdge(mark.left, slot.left, `Left edge of the mark of ${where}`);
		}
	}
}

/** The columns have no slot and no mark, in the heading and in every row. */
export function expectNoMarkSlots(layout: TableLayout, columns: number[]): void {
	for (const column of columns) {
		for (const cell of [layout.headings[column], ...layout.rows.map((cells) => cells[column])]) {
			expect(cell.slotCount, `Slots in column ${column}`).toBe(0);
			expect(cell.markCount, `Marks in column ${column}`).toBe(0);
		}
	}
}

/** The heading cells and the body cells of every column have the same padding. */
export function expectSamePadding(layout: TableLayout): void {
	for (const cells of layout.rows) {
		expect(cells.map((cell) => cell.padding)).toEqual(layout.headings.map((heading) => heading.padding));
	}
}

/** The left edge of a value or a badge is at the left edge of the heading text of its column. */
export function expectLeftUnderHeading(layout: TableLayout, column: number, edges: Edges | null, what: string): void {
	const label = edgesOf(layout.headings[column].label, `The heading text of column ${column}`);
	expectSameEdge(edgesOf(edges, what).left, label.left, `Left edge of ${what}`);
}

/** The left edge of a value or a badge is at the left edge of the content of its heading cell, which may be empty. */
export function expectLeftInHeadingCell(layout: TableLayout, column: number, edges: Edges | null, what: string): void {
	expectSameEdge(edgesOf(edges, what).left, layout.headings[column].contentLeft, `Left edge of ${what}`);
}
