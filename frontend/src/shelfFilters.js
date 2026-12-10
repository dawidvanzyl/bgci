import { isProblem } from './coverFlag.js';
import { WEIGHT_LEVELS, weightLevel } from './weightLevels.js';

export const PLAYER_CHOICES = Object.freeze([1, 2, 3, 4, 5, 6]);

export const TIME_CHOICES = Object.freeze([30, 45, 60, 90, 120]);

const source = (key, label, shortLabel) => Object.freeze({ key, label, shortLabel });

export const SOURCES = Object.freeze([
	source('all', 'All sources', 'All'),
	source('bgg', 'From BGG', 'From BGG'),
	source('hand', 'By hand', 'By hand'),
	source('problem', 'Needs attention', 'Problems'),
]);

export const DEFAULT_FILTERS = Object.freeze({
	q: '',
	players: null,
	time: null,
	source: 'all',
	levels: new Set(),
});

export const playTimeOf = (game) => game.playTimeMinutes ?? game.maxPlayTimeMinutes ?? game.minPlayTimeMinutes ?? null;

function matchesPlayers(game, players) {
	if (!game.minPlayers) return false;
	return players >= game.minPlayers && players <= (game.maxPlayers ?? game.minPlayers);
}

function matchesSource(game, wanted, flag) {
	if (wanted === 'bgg') return Boolean(game.bggId);
	if (wanted === 'hand') return !game.bggId;
	return wanted !== 'problem' || isProblem(flag);
}

export function matchesFilters(game, filters, flag) {
	const text = filters.q.trim().toLowerCase();
	if (text && !game.name.toLowerCase().includes(text)) return false;
	if (filters.players && !matchesPlayers(game, filters.players)) return false;
	const playTime = playTimeOf(game);
	if (filters.time && (!playTime || playTime > filters.time)) return false;
	// A game with no weight has no level, so it matches no level
	if (filters.levels.size && (game.bggWeight == null || !filters.levels.has(weightLevel(game.bggWeight).key))) {
		return false;
	}
	return matchesSource(game, filters.source, flag);
}

export function activeFilters(filters) {
	const active = [];
	if (filters.players) active.push({ key: 'players', label: `${filters.players} players` });
	if (filters.time) active.push({ key: 'time', label: `≤ ${filters.time} min` });
	if (filters.source !== 'all') {
		active.push({ key: 'src', label: SOURCES.find((candidate) => candidate.key === filters.source).label });
	}
	for (const { key, label } of WEIGHT_LEVELS) {
		if (filters.levels.has(key)) active.push({ key: `level-${key}`, label });
	}
	return active;
}

export const filterCount = (filters) => activeFilters(filters).length;

export const filtersOn = (filters) => filters.q.trim() !== '' || filterCount(filters) > 0;

export function toggleLevel(filters, level) {
	const levels = new Set(filters.levels);
	if (!levels.delete(level)) levels.add(level);
	return { ...filters, levels };
}

export function removeFilter(filters, key) {
	if (key === 'players') return { ...filters, players: null };
	if (key === 'time') return { ...filters, time: null };
	if (key === 'src') return { ...filters, source: 'all' };
	const levels = new Set(filters.levels);
	levels.delete(key.slice('level-'.length));
	return { ...filters, levels };
}

export const clearFilters = (filters) => ({
	...filters,
	players: null,
	time: null,
	source: 'all',
	levels: new Set(),
});

export const clearAll = (filters) => ({ ...clearFilters(filters), q: '' });
