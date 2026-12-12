import { formatRatingCount } from './ratingCount.js';

const PLOT = { left: 5, right: 255, top: 5, bottom: 59 };
export const METRIC_PLOT = Object.freeze({ height: 200, left: 40, right: 580, top: 30, bottom: 160 });

const oneDecimal = (value) => (value == null ? null : Number(value.toFixed(1)));
export const inTenths = (value) => Math.round(oneDecimal(value) * 10);
const decimalText = (value) => (value == null ? '' : value.toFixed(1));
const rankText = (rank) => `#${rank}`;

const CHARTS = {
	rating: { name: 'Rating', value: (s) => oneDecimal(s.bggRating), format: decimalText, invert: false },
	weight: { name: 'Weight', value: (s) => oneDecimal(s.bggWeight), format: decimalText, invert: false },
	ratingCount: { name: 'Ratings', value: (s) => s.bggRatingCount, format: formatRatingCount, invert: false },
	rank: { name: 'Rank', value: (s) => s.bggRank, format: rankText, invert: true },
};

export function formatSnapshotDate(takenAt) {
	const date = new Date(takenAt);
	const twoDigits = (value) => String(value).padStart(2, '0');
	return `${date.getFullYear()}-${twoDigits(date.getMonth() + 1)}-${twoDigits(date.getDate())}`;
}

export function formatSnapshotRow(snapshot) {
	const rankRanked = snapshot.bggRank != null;
	return {
		date: formatSnapshotDate(snapshot.takenAt),
		rating: decimalText(snapshot.bggRating),
		weight: decimalText(snapshot.bggWeight),
		ratingCount: snapshot.bggRatingCount == null ? '' : formatRatingCount(snapshot.bggRatingCount),
		rank: rankRanked ? rankText(snapshot.bggRank) : 'Not ranked',
		rankRanked,
	};
}

const titleFor = (direction, amount) => `${direction} ${amount} from the snapshot before`;

export function ratingMark(current, previous) {
	if (current == null || previous == null) return null;
	const difference = inTenths(current) - inTenths(previous);
	if (difference === 0) return null;
	const amount = (Math.abs(difference) / 10).toFixed(1);
	return difference > 0
		? { text: `+${amount}`, tone: 'better', title: titleFor('Up', amount) }
		: { text: `−${amount}`, tone: 'worse', title: titleFor('Down', amount) };
}

/** A change that is neither better nor worse, such as the weight or the rating count. */
function neutralMark(difference, amount) {
	if (difference === 0) return null;
	return difference > 0
		? { text: `+${amount}`, tone: 'neutral', title: titleFor('Up', amount) }
		: { text: `−${amount}`, tone: 'neutral', title: titleFor('Down', amount) };
}

export function weightMark(current, previous) {
	if (current == null || previous == null) return null;
	const difference = inTenths(current) - inTenths(previous);
	return neutralMark(difference, (Math.abs(difference) / 10).toFixed(1));
}

export function ratingCountMark(current, previous) {
	if (current == null || previous == null) return null;
	const difference = current - previous;
	return neutralMark(difference, formatRatingCount(Math.abs(difference)));
}

export function rankMark(current, previous) {
	if (current == null || previous == null || current === previous) return null;
	const places = Math.abs(current - previous);
	const amount = `${places} ${places === 1 ? 'place' : 'places'}`;
	return current < previous
		? { text: `▲ ${places}`, tone: 'better', title: titleFor('Up', amount) }
		: { text: `▼ ${places}`, tone: 'worse', title: titleFor('Down', amount) };
}

/** Takes the snapshots newest first, as the API returns them. */
export function historyView(snapshots, { pageSize = 10 } = {}) {
	const rows = snapshots.map((snapshot, index) => {
		const before = snapshots[index + 1];
		return {
			...formatSnapshotRow(snapshot),
			isAdded: before === undefined,
			ratingMark: ratingMark(snapshot.bggRating, before?.bggRating),
			weightMark: weightMark(snapshot.bggWeight, before?.bggWeight),
			ratingCountMark: ratingCountMark(snapshot.bggRatingCount, before?.bggRatingCount),
			rankMark: rankMark(snapshot.bggRank, before?.bggRank),
		};
	});
	const moreRows = rows.slice(pageSize);
	return {
		count: rows.length,
		showCharts: rows.length >= 2,
		rows,
		firstRows: rows.slice(0, pageSize),
		moreRows,
		showAllLabel: moreRows.length > 0 ? `Show all ${rows.length} snapshots` : null,
	};
}

/** Places `{ takenAt, value }` entries in a plot, 260 by 64 unless given. With `invert` the lowest value is at the top. */
export function chartPoints(values, { invert = false, plot = PLOT } = {}) {
	const times = values.map((entry) => Date.parse(entry.takenAt));
	const amounts = values.map((entry) => entry.value);
	const firstTime = Math.min(...times);
	const timeSpan = Math.max(...times) - firstTime;
	const lowest = Math.min(...amounts);
	const amountSpan = Math.max(...amounts) - lowest;
	return values.map((entry, index) => {
		const across = timeSpan === 0 ? 0.5 : (times[index] - firstTime) / timeSpan;
		const height = amountSpan === 0 ? 0.5 : (entry.value - lowest) / amountSpan;
		const down = invert ? height : 1 - height;
		return {
			x: plot.left + across * (plot.right - plot.left),
			y: plot.top + down * (plot.bottom - plot.top),
		};
	});
}

/** The metrics that have a value in any snapshot. An expansion has no rank. */
export function availableMetrics(snapshots, { isExpansion = false } = {}) {
	return Object.keys(CHARTS).filter(
		(metric) =>
			!(isExpansion && metric === 'rank') && snapshots.some((snapshot) => CHARTS[metric].value(snapshot) != null)
	);
}

export const metricName = (metric) => (metric === 'all' ? 'All' : CHARTS[metric].name);

export const metricText = (metric, value) => CHARTS[metric].format(value);

/** Takes the snapshots newest first and returns the chart of one metric, oldest point first. */
export function metricChart(snapshots, metric) {
	const chart = CHARTS[metric];
	const values = snapshots
		.map((snapshot) => ({ takenAt: snapshot.takenAt, value: chart.value(snapshot) }))
		.filter((entry) => entry.value != null)
		.reverse();
	if (values.length < 2) return { enough: false };

	const amounts = values.map((entry) => entry.value);
	const [lowest, highest] = [Math.min(...amounts), Math.max(...amounts)];
	const [top, bottom] = chart.invert ? [lowest, highest] : [highest, lowest];
	const firstDate = formatSnapshotDate(values[0].takenAt);
	const lastDate = formatSnapshotDate(values.at(-1).takenAt);
	const places = chartPoints(values, { invert: chart.invert, plot: METRIC_PLOT });
	return {
		enough: true,
		ariaLabel: `${chart.name} from ${firstDate} to ${lastDate}`,
		topText: chart.format(top),
		bottomText: chart.format(bottom),
		firstDate,
		lastDate,
		points: values.map((entry, index) => ({
			...places[index],
			title: `${formatSnapshotDate(entry.takenAt)}: ${chart.format(entry.value)}`,
		})),
	};
}
