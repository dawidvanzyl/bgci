import { PLAYER_CHOICES, SOURCES, TIME_CHOICES } from './shelfFilters.js';
import { SORTS } from './shelfModel.js';
import { WEIGHT_LEVELS } from './weightLevels.js';

export const MODES = Object.freeze(['base', 'families', 'expansions']);

export const VIEWS = Object.freeze(['covers', 'list']);

const keys = (choices) => choices.map((choice) => choice.key);

const oneOf = (value, allowed, fallback) => (allowed.includes(value) ? value : fallback);

export function toSaved({ sort, players, time, source, levels, mode, desktopView, phoneView }) {
	return { sort, players, time, source, levels: [...levels], mode, desktopView, phoneView };
}

function parse(text) {
	try {
		return JSON.parse(text) ?? {};
	} catch {
		return {};
	}
}

export function fromSaved(text) {
	const saved = parse(text);
	const levels = Array.isArray(saved.levels) ? saved.levels : [];
	return {
		sort: oneOf(saved.sort, keys(SORTS), 'name'),
		players: oneOf(saved.players, PLAYER_CHOICES, null),
		time: oneOf(saved.time, TIME_CHOICES, null),
		source: oneOf(saved.source, keys(SOURCES), 'all'),
		levels: keys(WEIGHT_LEVELS).filter((key) => levels.includes(key)),
		mode: oneOf(saved.mode, MODES, 'base'),
		desktopView: oneOf(saved.desktopView, VIEWS, 'covers'),
		phoneView: oneOf(saved.phoneView, VIEWS, 'list'),
	};
}
