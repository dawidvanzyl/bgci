import { availableMetrics, formatSnapshotDate, metricName, metricText } from './metricHistory.js';

const WIDE_FROM = 560;

// The plot uses the values as the API gives them. Only the written values are rounded.
export const STACK_METRICS = Object.freeze([
	{ key: 'rating', value: (s) => s.bggRating, flip: false, minimumSpan: () => 0.5 },
	{ key: 'ratingCount', value: (s) => s.bggRatingCount, flip: false, minimumSpan: (h) => Math.max(500, 0.05 * h) },
	{ key: 'rank', value: (s) => s.bggRank, flip: true, minimumSpan: (h) => Math.max(20, 0.1 * h) },
	{ key: 'weight', value: (s) => s.bggWeight, flip: false, minimumSpan: () => 0.5 },
]);

const metricOf = (key) => STACK_METRICS.find((metric) => metric.key === key);

export const smallestSpan = (key, highest) => metricOf(key).minimumSpan(highest);

export function rowScale(values, span) {
	const low = Math.min(...values);
	const high = Math.max(...values);
	if (high - low >= span) return { low, high };
	const middle = (low + high) / 2;
	return { low: middle - span / 2, high: middle + span / 2 };
}

export function stackGeometry(width, phone) {
	if (width >= WIDE_FROM) {
		return { narrow: false, left: 190, right: width - 24, rowHeight: 64, plotHeight: 36, plotOffset: 12 };
	}
	return {
		narrow: true,
		left: 16,
		right: width - 16,
		rowHeight: phone ? 62 : 78,
		plotHeight: phone ? 26 : 34,
		plotOffset: phone ? 28 : 30,
	};
}

const oldestFirst = (snapshots) => [...snapshots].reverse();

function shownMetrics(snapshots, isExpansion) {
	const available = availableMetrics(snapshots, { isExpansion });
	return STACK_METRICS.filter((metric) => available.includes(metric.key));
}

/** One row of the chart. `snapshots` are oldest first and `xs` holds the x of each. */
export function stackRow(key, snapshots, xs, { plotTop, plotHeight }) {
	const metric = metricOf(key);
	const name = metricName(key);
	const known = snapshots
		.map((snapshot, index) => ({ x: xs[index], value: metric.value(snapshot) }))
		.filter((entry) => entry.value != null);
	if (known.length === 0) {
		return {
			metric: key,
			name,
			flat: false,
			noValue: true,
			rangeText: '',
			suffixText: ' · no value from BGG',
			points: [],
		};
	}
	const values = known.map((entry) => entry.value);
	const flat = values.every((value) => value === values[0]);
	const { low, high } = rowScale(values, smallestSpan(key, Math.max(...values)));
	const points = known.map(({ x, value }) => {
		const height = (value - low) / (high - low);
		return { x, y: plotTop + (metric.flip ? height : 1 - height) * plotHeight };
	});
	return {
		metric: key,
		name,
		flat,
		noValue: false,
		rangeText: `${metricText(key, values[0])} → ${metricText(key, values.at(-1))}`,
		suffixText: flat ? ' · no change' : '',
		points,
	};
}

/** Takes the snapshots newest first, as the API returns them. Everything it returns is oldest first. */
export function stackedChart(snapshots, { isExpansion = false, width, phone = false }) {
	const ordered = oldestFirst(snapshots);
	const { narrow, left, right, rowHeight, plotHeight, plotOffset } = stackGeometry(width, phone);
	const times = ordered.map((snapshot) => Date.parse(snapshot.takenAt));
	const timeSpan = times.at(-1) - times[0];
	const snapshotXs = times.map((time) => left + (timeSpan === 0 ? 0 : (time - times[0]) / timeSpan) * (right - left));
	const rows = shownMetrics(ordered, isExpansion).map(({ key }, index) => {
		const top = index * rowHeight;
		const plotTop = top + plotOffset;
		return { ...stackRow(key, ordered, snapshotXs, { plotTop, plotHeight }), top, plotTop };
	});
	const bottom = rows.length * rowHeight + 4;
	return {
		width,
		height: bottom + 26,
		narrow,
		left,
		right,
		bottom,
		snapshotXs,
		firstDate: formatSnapshotDate(ordered[0].takenAt),
		lastDate: formatSnapshotDate(ordered.at(-1).takenAt),
		rows,
	};
}

/** The index of the snapshot closest to `x`. A tie goes to the earlier one. */
export function nearestSnapshot(snapshotXs, x) {
	return snapshotXs.reduce((best, at, index) => (Math.abs(at - x) < Math.abs(snapshotXs[best] - x) ? index : best), 0);
}

/** `index` counts from the oldest snapshot. */
export function readoutValues(snapshots, index, isExpansion = false) {
	const snapshot = oldestFirst(snapshots)[index];
	return {
		date: formatSnapshotDate(snapshot.takenAt),
		added: index === 0,
		values: shownMetrics(snapshots, isExpansion)
			.filter((metric) => metric.value(snapshot) != null)
			.map((metric) => ({
				metric: metric.key,
				name: metricName(metric.key),
				text: metricText(metric.key, metric.value(snapshot)),
			})),
	};
}

/** The index, oldest first, of the snapshot of that time, else of the latest one. */
export function selectedIndex(snapshots, selectedTakenAt) {
	const index = oldestFirst(snapshots).findIndex((snapshot) => snapshot.takenAt === selectedTakenAt);
	return index === -1 ? snapshots.length - 1 : index;
}
