import { describe, expect, it } from 'vitest';
import {
	nearestSnapshot,
	readoutValues,
	rowScale,
	selectedIndex,
	smallestSpan,
	stackGeometry,
	stackRow,
	stackedChart,
} from '../src/stackedHistory.js';
import { createSnapshot } from './factories/snapshotFactory.js';

const at = (day) => `2026-01-0${day}T12:00:00Z`;
const wide = { width: 800 };
const rowOf = (chart, metric) => chart.rows.find((row) => row.metric === metric);

describe('row scale', () => {
	it(
		'uses the smallest span centred on values that span less than it, so a small move draws small',
		{ tags: ['166UC1'] },
		() => {
			const weight = rowScale([2.31, 2.3], smallestSpan('weight', 2.31));
			expect(weight.low).toBeCloseTo(2.055);
			expect(weight.high).toBeCloseTo(2.555);
			expect(smallestSpan('rank', 100)).toBe(20);
			expect(smallestSpan('rank', 1000)).toBe(100);
			expect(smallestSpan('ratingCount', 2000)).toBe(500);
			expect(smallestSpan('ratingCount', 40000)).toBe(2000);

			const chart = stackedChart(
				[createSnapshot({ takenAt: at(2), bggWeight: 2.3 }), createSnapshot({ takenAt: at(1), bggWeight: 2.31 })],
				wide
			);
			const row = rowOf(chart, 'weight');
			const move = Math.abs(row.points[1].y - row.points[0].y);
			expect(move).toBeGreaterThan(0);
			expect(move).toBeLessThan(stackGeometry(wide.width, false).plotHeight / 5);
			expect(row.flat).toBe(false);
			expect(row.rangeText).toBe('2.3 → 2.3');
			expect(row.suffixText).toBe('');
		}
	);

	it('keeps the values of a row that spans at least the smallest span', { tags: ['166UC3'] }, () => {
		expect(rowScale([6, 7], 0.5)).toEqual({ low: 6, high: 7 });
	});
});

describe('nearest snapshot', () => {
	it('is the snapshot whose time is closest to the pointer', { tags: ['166UC2'] }, () => {
		const chart = stackedChart(
			[createSnapshot({ takenAt: at(9) }), createSnapshot({ takenAt: at(3) }), createSnapshot({ takenAt: at(1) })],
			wide
		);
		const [first, middle, latest] = chart.snapshotXs;

		expect(middle - first).toBeCloseTo((latest - first) / 4);
		expect(nearestSnapshot(chart.snapshotXs, first - 50)).toBe(0);
		expect(nearestSnapshot(chart.snapshotXs, latest + 50)).toBe(2);
		expect(nearestSnapshot(chart.snapshotXs, middle + 1)).toBe(1);
		expect(nearestSnapshot(chart.snapshotXs, middle + (latest - middle) * 0.6)).toBe(2);
		expect(nearestSnapshot([10, 20], 15)).toBe(0);
	});
});

describe('stacked chart', () => {
	it('stacks rating, ratings, rank and weight, and leaves rank out for an expansion', { tags: ['166UC4'] }, () => {
		const snapshots = [createSnapshot({ takenAt: at(2) }), createSnapshot({ takenAt: at(1) })];

		const keys = (chart) => chart.rows.map((row) => row.metric);

		expect(keys(stackedChart(snapshots, wide))).toEqual(['rating', 'ratingCount', 'rank', 'weight']);
		expect(keys(stackedChart(snapshots, { ...wide, isExpansion: true }))).toEqual(['rating', 'ratingCount', 'weight']);
	});

	it('puts every snapshot at the left edge when their times are equal', { tags: ['166UC5'] }, () => {
		const chart = stackedChart([createSnapshot(), createSnapshot()], wide);

		expect(chart.snapshotXs).toEqual([chart.left, chart.left]);
	});

	it('puts the labels beside the rows from 560px and above them below it', { tags: ['166UC6'] }, () => {
		expect(stackGeometry(560, false)).toMatchObject({ narrow: false, left: 190, right: 536 });
		expect(stackGeometry(559, false)).toMatchObject({ narrow: true, left: 16, rowHeight: 78 });
		expect(stackGeometry(347, true)).toMatchObject({ narrow: true, right: 331, rowHeight: 62 });
	});

	it('marks a row whose value never changes', { tags: ['166UC7'] }, () => {
		const chart = stackedChart([createSnapshot({ takenAt: at(2) }), createSnapshot({ takenAt: at(1) })], wide);

		expect(rowOf(chart, 'rating')).toMatchObject({ flat: true, suffixText: ' · no change' });
	});

	it('says so for a row with no value to draw', { tags: ['166UC8'] }, () => {
		const row = stackRow('rank', [createSnapshot({ bggRank: null })], [16], { plotTop: 12, plotHeight: 36 });

		expect(row).toMatchObject({ noValue: true, rangeText: '', suffixText: ' · no value from BGG', points: [] });
	});

	it('draws a better rank higher', { tags: ['166UC9'] }, () => {
		const chart = stackedChart(
			[createSnapshot({ takenAt: at(2), bggRank: 100 }), createSnapshot({ takenAt: at(1), bggRank: 400 })],
			wide
		);
		const [older, newer] = rowOf(chart, 'rank').points;

		expect(newer.y).toBeLessThan(older.y);
	});
});

describe('readout', () => {
	const snapshots = [
		createSnapshot({ takenAt: at(2), bggRating: 7.449, bggRank: 12 }),
		createSnapshot({ takenAt: at(1), bggRating: 7, bggWeight: 2, bggRank: null }),
	];

	it('marks only the first snapshot as added and skips a metric with no value', { tags: ['166UC10'] }, () => {
		const first = readoutValues(snapshots, 0);

		expect(first.added).toBe(true);
		expect(first.values.map((value) => value.metric)).toEqual(['rating', 'ratingCount', 'weight']);
		expect(first.values.map((value) => value.text)).toEqual(['7.0', '52.9k', '2.0']);
		expect(readoutValues(snapshots, 1).added).toBe(false);
	});

	it('writes the values in the formats of the History section', { tags: ['166UC11'] }, () => {
		expect(readoutValues(snapshots, 1).values.map((value) => `${value.name} ${value.text}`)).toEqual([
			'Rating 7.4',
			'Ratings 52.9k',
			'Rank #12',
			'Weight 2.3',
		]);
	});

	it('selects the snapshot of the stored time, else the latest', { tags: ['166UC12'] }, () => {
		expect(selectedIndex(snapshots, at(1))).toBe(0);
		expect(selectedIndex(snapshots, null)).toBe(1);
		expect(selectedIndex(snapshots, at(9))).toBe(1);
	});
});
