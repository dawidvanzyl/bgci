import { formatSnapshotDate, inTenths } from './metricHistory.js';
import { WEIGHT_LEVELS, weightLevel } from './weightLevels.js';

export const CHANGES_GAME_LIMIT = 10;

const newestFirst = (timeOf) => (a, b) => Date.parse(timeOf(b)) - Date.parse(timeOf(a));

/** The games whose history the latest changes are read from. */
export function gamesForChanges(games) {
	return games
		.filter((game) => game.bggId && game.lastChangedAt)
		.sort(newestFirst((game) => game.lastChangedAt))
		.slice(0, CHANGES_GAME_LIMIT);
}

const arrow = (change) => (change < 0 ? '▼' : '▲');
const toneOf = (change) => (change < 0 ? 'worse' : 'better');
const mark = (change, label, amount) => ({ text: `${label} ${arrow(change)}${amount}`, tone: toneOf(change) });

function ratingChangeMark(newer, older) {
	if (newer.bggRating == null || older.bggRating == null) return null;
	const tenths = inTenths(newer.bggRating) - inTenths(older.bggRating);
	return mark(tenths, '★', (Math.abs(tenths) / 10).toFixed(1));
}

// A lower rank number is a better rank
function rankChangeMark(newer, older) {
	if (newer.bggRank == null || older.bggRank == null) return null;
	const places = older.bggRank - newer.bggRank;
	return mark(places, 'rank', Math.abs(places));
}

/** Takes `{ game, snapshots }` entries, each with its snapshots newest first, as the API returns them. */
export function latestChanges(entries) {
	return entries
		.filter(({ snapshots }) => snapshots.length >= 2)
		.sort(newestFirst(({ snapshots }) => snapshots[0].takenAt))
		.map(({ game, snapshots: [newer, older] }) => ({
			gameId: game.id,
			name: game.name,
			date: formatSnapshotDate(newer.takenAt),
			ratingMark: ratingChangeMark(newer, older),
			rankMark: rankChangeMark(newer, older),
		}));
}

/** The number of games at each weight level. `share` is the length of a bar, in percent of the longest one. */
export function weightSpread(games) {
	const keys = games.filter((game) => game.bggWeight != null).map((game) => weightLevel(game.bggWeight).key);
	const counted = WEIGHT_LEVELS.map(({ key, label, range }) => ({
		key,
		label,
		range,
		count: keys.filter((candidate) => candidate === key).length,
	}));
	const largest = Math.max(1, ...counted.map((level) => level.count));
	return counted.map((level) => ({ ...level, share: (level.count / largest) * 100 }));
}
