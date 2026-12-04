import { describe, expect, it } from 'vitest';
import {
	chartModel,
	chartPoints,
	expansionHistoryLabel,
	formatSnapshotRow,
	historyView,
	rankMark,
	ratingMark,
} from '../src/metricHistory.js';
import { createHistory, createSnapshot } from './factories/snapshotFactory.js';

const workedExample = [
	createSnapshot({
		takenAt: '2026-12-01T12:00:00Z',
		bggRating: 8.6,
		bggWeight: 3.2,
		bggRatingCount: 52900,
		bggRank: 57,
	}),
	createSnapshot({
		takenAt: '2026-11-10T12:00:00Z',
		bggRating: 8.5,
		bggWeight: 3.2,
		bggRatingCount: 51000,
		bggRank: 60,
	}),
	createSnapshot({
		takenAt: '2026-10-01T12:00:00Z',
		bggRating: 8.5,
		bggWeight: 3.3,
		bggRatingCount: 49800,
		bggRank: 58,
	}),
	createSnapshot({
		takenAt: '2026-09-01T12:00:00Z',
		bggRating: 8.5,
		bggWeight: 3.3,
		bggRatingCount: 48000,
		bggRank: null,
	}),
];

describe('ratingMark', () => {
	it.each([
		[8.6, 8.5, '+0.1', 'better', 'Up 0.1 from the snapshot before'],
		[8.5, 8.6, '−0.1', 'worse', 'Down 0.1 from the snapshot before'],
		[7.3, 7.1, '+0.2', 'better', 'Up 0.2 from the snapshot before'],
	])('marks a rating of %s after %s as %s', { tags: ['144UC6'] }, (current, previous, text, tone, title) => {
		expect(ratingMark(current, previous)).toEqual({ text, tone, title });
	});
});

describe('rankMark', () => {
	it.each([
		[57, 60, '▲ 3', 'better', 'Up 3 places from the snapshot before'],
		[60, 57, '▼ 3', 'worse', 'Down 3 places from the snapshot before'],
		[57, 58, '▲ 1', 'better', 'Up 1 place from the snapshot before'],
		[58, 57, '▼ 1', 'worse', 'Down 1 place from the snapshot before'],
	])('marks a rank of %i after %i as %s', { tags: ['144UC7'] }, (current, previous, text, tone, title) => {
		expect(rankMark(current, previous)).toEqual({ text, tone, title });
	});
});

describe('change marks that do not show', () => {
	it('gives no rating mark when both ratings show the same at one decimal', { tags: ['144UC8'] }, () => {
		expect(ratingMark(8.53, 8.47)).toBeNull();
	});

	it('gives no mark when there is no snapshot before', { tags: ['144UC8'] }, () => {
		const [row] = historyView([createSnapshot()]).rows;

		expect(row.ratingMark).toBeNull();
		expect(row.rankMark).toBeNull();
	});

	it.each([
		[58, null],
		[null, 58],
		[58, 58],
	])('gives no rank mark for a rank of %s after %s', { tags: ['144UC8'] }, (current, previous) => {
		expect(rankMark(current, previous)).toBeNull();
	});

	it('marks only the changes of the worked example', { tags: ['144UC8'] }, () => {
		const marks = historyView(workedExample).rows.map((row) => [
			row.ratingMark?.text ?? null,
			row.rankMark?.text ?? null,
		]);

		expect(marks).toEqual([
			['+0.1', '▲ 3'],
			[null, '▼ 2'],
			[null, null],
			[null, null],
		]);
	});
});

describe('formatSnapshotRow', () => {
	it('formats the date, the decimals, the rating count and the rank', { tags: ['144UC9'] }, () => {
		const snapshot = createSnapshot({
			takenAt: '2026-12-03T12:00:00Z',
			bggRating: 8,
			bggWeight: 3.86,
			bggRatingCount: 52900,
			bggRank: 123,
		});

		expect(formatSnapshotRow(snapshot)).toEqual({
			date: '2026-12-03',
			rating: '8.0',
			weight: '3.9',
			ratingCount: '52.9k',
			rank: '#123',
			rankRanked: true,
		});
	});

	it('reads Not ranked for a snapshot with no rank', { tags: ['144UC9'] }, () => {
		const row = formatSnapshotRow(createSnapshot({ bggRank: null }));

		expect(row.rank).toBe('Not ranked');
		expect(row.rankRanked).toBe(false);
	});

	it('leaves a missing rating, weight and rating count empty', () => {
		const row = formatSnapshotRow(createSnapshot({ bggRating: null, bggWeight: null, bggRatingCount: null }));

		expect([row.rating, row.weight, row.ratingCount]).toEqual(['', '', '']);
	});
});

describe('historyView', () => {
	it('shows one snapshot as an added row with no charts', { tags: ['144UC10'] }, () => {
		const view = historyView(createHistory(1));

		expect(view.showCharts).toBe(false);
		expect(view.firstRows).toHaveLength(1);
		expect(view.firstRows[0].isAdded).toBe(true);
		expect(view.showAllLabel).toBeNull();
	});

	it('shows all of ten snapshots with charts and no Show all', { tags: ['144UC10'] }, () => {
		const view = historyView(createHistory(10));

		expect(view.showCharts).toBe(true);
		expect(view.firstRows).toHaveLength(10);
		expect(view.moreRows).toHaveLength(0);
		expect(view.showAllLabel).toBeNull();
		expect(view.rows.map((row) => row.isAdded)).toEqual([...Array(9).fill(false), true]);
	});

	it('shows the newest ten of eleven snapshots and offers the rest', { tags: ['144UC10'] }, () => {
		const view = historyView(createHistory(11));

		expect(view.firstRows.map((row) => row.date)).toEqual(
			[11, 10, 9, 8, 7, 6, 5, 4, 3, 2].map((day) => `2026-01-${String(day).padStart(2, '0')}`)
		);
		expect(view.moreRows.map((row) => row.date)).toEqual(['2026-01-01']);
		expect(view.showAllLabel).toBe('Show all 11 snapshots');
	});
});

describe('chartPoints', () => {
	const entries = (...values) => values.map((value, index) => ({ takenAt: `2026-0${index + 1}-01T12:00:00Z`, value }));

	it('puts rank 1 at the top and the largest rank at the bottom', { tags: ['144UC11'] }, () => {
		const points = chartPoints(entries(40, 1, 90), { invert: true });

		expect(points[1].y).toBe(5);
		expect(points[2].y).toBe(59);
	});

	it('puts the highest rating at the top', { tags: ['144UC11'] }, () => {
		const points = chartPoints(entries(7.1, 8.6, 6.9));

		expect(points[1].y).toBe(5);
		expect(points[2].y).toBe(59);
	});

	it('places the points by time across the plot', () => {
		const points = chartPoints([
			{ takenAt: '2026-01-01T12:00:00Z', value: 1 },
			{ takenAt: '2026-01-02T12:00:00Z', value: 2 },
			{ takenAt: '2026-01-05T12:00:00Z', value: 3 },
		]);

		expect(points.map((point) => point.x)).toEqual([5, 67.5, 255]);
	});

	it('centres a single value', () => {
		expect(chartPoints(entries(7))).toEqual([{ x: 130, y: 32 }]);
	});
});

describe('chartModel', () => {
	it('starts the rank chart at the first ranked snapshot', () => {
		const chart = chartModel(workedExample, 'rank');

		expect(chart).toMatchObject({
			name: 'Rank',
			now: '#57',
			ariaLabel: 'Rank from 2026-10-01 to 2026-12-01',
			rangeText: 'top #57 · bottom #60',
			showPoints: true,
		});
		expect(chart.points).toHaveLength(3);
	});

	it('shows the newest rating count and its range in the compact form', () => {
		const chart = chartModel(workedExample, 'ratingCount');

		expect(chart.now).toBe('52.9k');
		expect(chart.rangeText).toBe('top 52.9k · bottom 48k');
	});

	it.each([
		[10, true],
		[11, false],
	])('with %i snapshots shows every point: %s', (count, showPoints) => {
		expect(chartModel(createHistory(count), 'rating').showPoints).toBe(showPoints);
	});

	it('shows only the last point in a long history, even for a chart with fewer values', () => {
		const snapshots = createHistory(11).map((snapshot, index) =>
			index < 9 ? snapshot : { ...snapshot, bggRank: null }
		);

		const chart = chartModel(snapshots, 'rank');

		expect(chart.points).toHaveLength(9);
		expect(chart.showPoints).toBe(false);
	});

	it('keeps its name and an empty plot when no snapshot has the value', () => {
		const chart = chartModel([createSnapshot({ bggRank: null })], 'rank');

		expect(chart).toMatchObject({ name: 'Rank', now: '', rangeText: '', points: [] });
	});
});

describe('expansionHistoryLabel', () => {
	it.each([
		[0, 'History · 0 snapshots'],
		[1, 'History · 1 snapshot, last change 2026-01-01'],
		[4, 'History · 4 snapshots, last change 2026-01-04'],
	])('labels a history of %i', (count, label) => {
		expect(expansionHistoryLabel(createHistory(count))).toBe(label);
	});
});
