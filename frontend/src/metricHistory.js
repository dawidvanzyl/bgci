import { formatRatingCount } from './ratingCount.js';

const PLOT = { left: 5, right: 255, top: 5, bottom: 59 };
const MAX_POINTS_SHOWN = 10;

const oneDecimal = (value) => (value == null ? null : Number(value.toFixed(1)));
const inTenths = (value) => Math.round(oneDecimal(value) * 10);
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

/** Places `{ takenAt, value }` entries in a 260 by 64 plot. With `invert` the lowest value is at the top. */
export function chartPoints(values, { invert = false } = {}) {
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
			x: PLOT.left + across * (PLOT.right - PLOT.left),
			y: PLOT.top + down * (PLOT.bottom - PLOT.top),
		};
	});
}

/** Takes the snapshots newest first and returns one chart of `rating`, `weight`, `ratingCount` or `rank`. */
export function chartModel(snapshots, metric) {
	const chart = CHARTS[metric];
	const values = snapshots
		.map((snapshot) => ({ takenAt: snapshot.takenAt, value: chart.value(snapshot) }))
		.filter((entry) => entry.value != null)
		.reverse();
	if (values.length === 0) {
		return {
			name: chart.name,
			now: '',
			ariaLabel: chart.name,
			firstDate: '',
			lastDate: '',
			rangeText: '',
			points: [],
			showPoints: false,
		};
	}

	const amounts = values.map((entry) => entry.value);
	const [lowest, highest] = [Math.min(...amounts), Math.max(...amounts)];
	const [best, worst] = chart.invert ? [lowest, highest] : [highest, lowest];
	const firstDate = formatSnapshotDate(values[0].takenAt);
	const lastDate = formatSnapshotDate(values.at(-1).takenAt);
	return {
		name: chart.name,
		now: chart.format(values.at(-1).value),
		ariaLabel: `${chart.name} from ${firstDate} to ${lastDate}`,
		firstDate,
		lastDate,
		rangeText: `top ${chart.format(best)} · bottom ${chart.format(worst)}`,
		points: chartPoints(values, { invert: chart.invert }),
		showPoints: snapshots.length <= MAX_POINTS_SHOWN,
	};
}

export function expansionHistoryLabel(snapshots) {
	const count = snapshots.length;
	const summary = `${count} ${count === 1 ? 'snapshot' : 'snapshots'}`;
	const lastChange = count > 0 ? `, last change ${formatSnapshotDate(snapshots[0].takenAt)}` : '';
	return `History · ${summary}${lastChange}`;
}
