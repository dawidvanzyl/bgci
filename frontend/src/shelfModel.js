import { PROBLEM_FLAGS, isProblem } from './coverFlag.js';
import { ratingBadgeText } from './ratingCount.js';
import { relativeDate } from './relativeDate.js';
import { filtersOn, matchesFilters, playTimeOf } from './shelfFilters.js';
import { weightLevel, weightTooltipText } from './weightLevels.js';

const sort = (key, label, shortLabel, hook = key) => Object.freeze({ key, label, shortLabel, hook });

export const SORTS = Object.freeze([
	sort('name', 'Name A–Z', 'Name'),
	sort('rating', 'Highest rating', 'Rating'),
	sort('weight', 'Heaviest', 'Weight'),
	sort('added', 'Recently added', 'Newest'),
	sort('problems', 'Problems first', 'Problems', 'status'),
]);

const MINI_COVERS = 5;
const TILE_HUES = 360;
const TILE_STEP = 45;

export const plural = (count, word) => `${count} ${word}${count === 1 ? '' : 's'}`;

export function shortName(game, base) {
	const prefix = base ? `${base.name}: ` : '';
	return prefix && game.name.startsWith(prefix) ? game.name.slice(prefix.length) : game.name;
}

export function initials(name) {
	return name
		.split(/\s+/)
		.map((word) => word.match(/[\p{L}\p{N}]/u)?.[0] ?? '')
		.join('')
		.slice(0, 2)
		.toUpperCase();
}

export function tileClass(name) {
	let hash = 0;
	for (const character of name) hash = (hash * 31 + character.charCodeAt(0)) % TILE_HUES;
	return `tile-${Math.floor(hash / TILE_STEP)}`;
}

function playersText({ minPlayers, maxPlayers }) {
	if (!minPlayers) return null;
	return !maxPlayers || maxPlayers === minPlayers ? `${minPlayers} pl` : `${minPlayers}–${maxPlayers} pl`;
}

export function factsLine(game) {
	const playTime = playTimeOf(game);
	return [game.year && String(game.year), playersText(game), playTime && `${playTime} min`].filter(Boolean);
}

export function ratingLine(game, now) {
	if (game.bggRating == null) return null;
	return {
		text: ratingBadgeText(game.bggRating, game.bggRatingCount),
		updatedToday: Boolean(game.lastChangedAt) && relativeDate(game.lastChangedAt, now) === 'today',
	};
}

export const shortRating = (game) => (game.bggRating == null ? null : ratingBadgeText(game.bggRating, null));

export function weightTag(game, sortKey) {
	if (game.bggWeight == null) return null;
	return {
		label: weightLevel(game.bggWeight).label,
		figure: sortKey === 'weight' ? String(Number(Number(game.bggWeight).toFixed(2))) : null,
		title: weightTooltipText(game.bggWeight),
	};
}

const byName = (a, b) => a.name.localeCompare(b.name);

function problemRank(flag) {
	if (!flag) return PROBLEM_FLAGS.length + 1;
	return flag === 'hand' ? PROBLEM_FLAGS.length : PROBLEM_FLAGS.indexOf(flag);
}

function comparer(sortKey, flagOf) {
	const descending = (value) => (a, b) => value(b) - value(a) || byName(a, b);
	if (sortKey === 'rating') return descending((game) => game.bggRating ?? 0);
	if (sortKey === 'weight') return descending((game) => game.bggWeight ?? 0);
	if (sortKey === 'added') return descending((game) => Date.parse(game.addedAt) || 0);
	if (sortKey === 'problems') {
		return (a, b) => problemRank(flagOf(a)) - problemRank(flagOf(b)) || byName(a, b);
	}
	return byName;
}

export const sortGames = (games, sortKey, flagOf) => [...games].sort(comparer(sortKey, flagOf));

export function expansionSummary(kids, flagOf) {
	const flags = kids.map(flagOf);
	const rollup = PROBLEM_FLAGS.map((status) => ({ status, n: flags.filter((flag) => flag === status).length })).filter(
		({ n }) => n > 0
	);
	return {
		count: kids.length,
		minis: kids
			.slice(0, MINI_COVERS)
			.map((game, index) => ({ game, status: isProblem(flags[index]) ? flags[index] : null })),
		rollup,
		worst: rollup[0]?.status ?? null,
		problemCount: rollup.reduce((total, { n }) => total + n, 0),
	};
}

export function familyIndex(games) {
	const bases = games.filter((game) => !game.parentGameId);
	const kidsById = new Map(bases.map((base) => [base.id, []]));
	const orphans = [];
	for (const game of games) {
		if (!game.parentGameId) continue;
		(kidsById.get(game.parentGameId) ?? orphans).push(game);
	}
	return { bases, kidsById, orphans, expansions: games.filter((game) => game.parentGameId) };
}

const matcher = (ui, flagOf) => (game) => matchesFilters(game, ui, flagOf(game));

/** The ids of the games that miss the filters, while a filter is on. */
export function unmatchedIds(games, ui, flagOf) {
	if (!filtersOn(ui)) return new Set();
	const matches = matcher(ui, flagOf);
	return new Set(games.filter((game) => !matches(game)).map((game) => game.id));
}

export function buildShelf(games, ui, flagOf) {
	const { bases, kidsById, orphans } = familyIndex(games);
	const matches = matcher(ui, flagOf);
	const filtering = filtersOn(ui);
	const rows = [];
	for (const base of bases) {
		const kids = sortGames(kidsById.get(base.id), ui.sort, flagOf);
		const baseMatches = matches(base);
		const matchingKids = kids.filter(matches);
		if (!baseMatches && !matchingKids.length) continue;
		const openedByFilter = filtering && !baseMatches;
		rows.push({
			game: base,
			base,
			kids,
			matchingKids,
			open: kids.length > 0 && (ui.mode === 'families' || ui.open.has(base.id) || openedByFilter),
			dimmedIds: unmatchedIds(kids, ui, flagOf),
		});
	}
	for (const orphan of orphans.filter(matches)) {
		rows.push({ game: orphan, base: null, kids: [], matchingKids: [], open: false, dimmedIds: new Set() });
	}
	const compare = comparer(ui.sort, flagOf);
	return rows.sort((a, b) => compare(a.game, b.game));
}

export function groupExpansions(games, ui, flagOf) {
	const { bases, kidsById, orphans } = familyIndex(games);
	const matches = matcher(ui, flagOf);
	const group = (base, all) => {
		const kids = sortGames(all.filter(matches), ui.sort, flagOf);
		return { base, kids, shown: kids.length, total: all.length };
	};
	return [
		...sortGames(bases, ui.sort, flagOf).map((base) => group(base, kidsById.get(base.id))),
		group(null, orphans),
	].filter(({ shown }) => shown > 0);
}

export function shelfCount(games, ui, flagOf) {
	if (ui.mode === 'expansions') {
		const { expansions } = familyIndex(games);
		return { scope: 'expansions', shown: expansions.filter(matcher(ui, flagOf)).length, total: expansions.length };
	}
	const match = filtersOn(ui);
	const rows = buildShelf(games, ui, flagOf);
	const withBase = rows.filter((row) => row.base);
	const orphans = rows.length - withBase.length;
	const expansions = withBase.reduce((total, row) => total + (match ? row.matchingKids : row.kids).length, orphans);
	return { scope: 'games', shown: rows.length, baseGames: withBase.length, expansions, match };
}

export function countLine(count, layout) {
	if (count.scope === 'expansions') {
		return `${count.shown} of ${plural(count.total, 'expansion')}`;
	}
	const games = plural(count.baseGames, layout === 'phone' ? 'game' : 'base game');
	return `${games} · ${plural(count.expansions, 'expansion')}${count.match ? ' match' : ''}`;
}
