import { staleReason } from './freshness.js';
import { decimalOrNull, wholeOrNull } from './helpers.js';
import { ratingCountText } from './ratingCount.js';
import { relativeDate } from './relativeDate.js';
import { timeToNextRun } from './relativeTime.js';
import { playTimeOf } from './shelfFilters.js';
import { weightLevel, weightText, weightTooltipText } from './weightLevels.js';

const STATUS_WORDS = { sent: 'Sent', pending: 'Pending', failed: 'Failed', hand: 'By hand' };

export const STALE_TEXTS = { unread: 'Last refresh could not read it.', missed: 'A refresh was missed.' };

const PENDING_TEXT = 'Waiting to be sent to BGG.';

const BGG_REMOVE_TEXT =
	'It is also removed from your BGG collection. You cannot add it again until that remove is done.';

const BGG_EXPANSIONS_TEXT = 'Its BGG expansions are also removed from your BGG collection.';

export const READ_ONLY_REASON = 'BGG games are read-only. The nightly refresh keeps their values.';

const READ_ONLY_CODE = 'bgg-game-read-only';

const STORED_FIELDS = [
	'name',
	'year',
	'description',
	'minPlayers',
	'maxPlayers',
	'playTimeMinutes',
	'minPlayTimeMinutes',
	'maxPlayTimeMinutes',
	'bggRating',
	'bggWeight',
	'minAge',
	'bestPlayerCountMin',
	'bestPlayerCountMax',
	'coverImageUrl',
	'categories',
	'mechanics',
	'designers',
	'artists',
	'publishers',
	'subdomains',
];

export function gameStatus(game) {
	let key = 'hand';
	if (game.bggId) key = game.bggStatus === 'pending' || game.bggStatus === 'failed' ? game.bggStatus : 'sent';
	return { key, word: STATUS_WORDS[key] };
}

const byName = (a, b) => a.name.localeCompare(b.name);

const CREDIT_ROLES = [
	['designers', 'Designer', 'Designers'],
	['artists', 'Artist', 'Artists'],
	['publishers', 'Publisher', 'Publishers'],
];

/**
 * The credit rows of a game, one for each role that has names. A row shows at most `limit` names until the owner opens
 * it, and `more` counts the names it hides.
 */
export function creditRows(game, { limit, open = new Set() }) {
	return CREDIT_ROLES.map(([key, one, many]) => {
		const names = game[key] ?? [];
		const expanded = open.has(key) && names.length > limit;
		return {
			key,
			label: names.length === 1 ? one : many,
			shown: expanded ? names : names.slice(0, limit),
			more: Math.max(names.length - limit, 0),
			expanded,
		};
	}).filter((row) => row.shown.length);
}

export const ownedExpansionsOf = (game, games) =>
	games.filter((candidate) => candidate.parentGameId === game.id).sort(byName);

export const pendingWaitText = (bggReachable) =>
	bggReachable ? 'This takes a few seconds.' : 'BGG is unreachable, so it waits and retries.';

function calloutOf(status, staleText, bggReachable) {
	if (status.key === 'failed') return { kind: 'failed' };
	if (status.key === 'pending') {
		return { kind: 'pending', text: `${PENDING_TEXT} ${pendingWaitText(bggReachable)}` };
	}
	return staleText ? { kind: 'stale', text: staleText } : null;
}

const fact = (key, label, value, { sub = null, title = null, phoneLabel = label, phoneSub = sub } = {}) => ({
	key,
	label,
	phoneLabel,
	value,
	sub,
	phoneSub,
	title,
});

function ratingFact(game, now) {
	if (game.bggRating == null) return null;
	const updatedToday = Boolean(game.lastChangedAt) && relativeDate(game.lastChangedAt, now) === 'today';
	const count = game.bggRatingCount == null ? null : ratingCountText(game.bggRatingCount);
	const sub = [count, updatedToday ? 'updated today' : null].filter(Boolean).join(' · ');
	return fact('rating', 'Rating', Number(game.bggRating).toFixed(1), { sub: sub || null, phoneSub: count });
}

function weightFact({ bggWeight }) {
	if (bggWeight == null) return null;
	return fact('weight', 'Weight', weightText(bggWeight), {
		sub: weightLevel(bggWeight).label,
		title: weightTooltipText(bggWeight),
	});
}

function playersFact({ minPlayers, maxPlayers }) {
	if (!minPlayers) return null;
	const value = !maxPlayers || maxPlayers === minPlayers ? `${minPlayers}` : `${minPlayers}–${maxPlayers}`;
	return fact('players', 'Players', value);
}

function timeFact(game) {
	const playTime = playTimeOf(game);
	return playTime ? fact('time', 'Play time', `${playTime}′`, { phoneLabel: 'Time' }) : null;
}

function freshnessText(game, staleText, refresh, now) {
	if (!game.bggId) return 'Added by hand. No BGG values.';
	const next = refresh?.nextRunAt ? ` · next refresh ${timeToNextRun(refresh.nextRunAt, now)}` : '';
	return `${staleText ?? 'Read from BGG'}${next}`;
}

export function expansionSentence(count) {
	if (!count) return '';
	return count === 1 ? 'Its 1 expansion goes too.' : `Its ${count} expansions go too.`;
}

// A failed add never reached the BGG collection, so its remove takes nothing out of it
const isOnBgg = (game) => Boolean(game.bggId) && game.bggStatus !== 'failed';

export function removeNote(game, expansions) {
	const gameLeavesBgg = isOnBgg(game);
	return [
		expansionSentence(expansions.length),
		!gameLeavesBgg && expansions.some(isOnBgg) ? BGG_EXPANSIONS_TEXT : '',
		gameLeavesBgg ? BGG_REMOVE_TEXT : 'This cannot be undone.',
	]
		.filter(Boolean)
		.join(' ');
}

/** The expansions go first, so a remove that stops part way never leaves one without its base game. */
export const removalOrder = (game, games) => [...ownedExpansionsOf(game, games).map(({ id }) => id), game.id];

export function gamePageModel(game, games, { refresh, now, config }) {
	const status = gameStatus(game);
	const reason = staleReason(game, refresh, now);
	const staleText = reason ? STALE_TEXTS[reason] : null;
	const ownedExpansions = ownedExpansionsOf(game, games);
	return {
		parent: games.find((candidate) => candidate.id === game.parentGameId) ?? null,
		ownedExpansions,
		expansionCount: ownedExpansions.length,
		status,
		callout: calloutOf(status, staleText, config.bggReachable),
		facts: [ratingFact(game, now), weightFact(game), playersFact(game), timeFact(game)].filter(Boolean),
		freshness: freshnessText(game, staleText, refresh, now),
		isBgg: Boolean(game.bggId),
		canEdit: !game.bggId,
		removeNote: removeNote(game, ownedExpansions),
	};
}

/** The update replaces every stored field, so the fields that the form does not have go back unchanged. */
export function editPayload(game, fields) {
	const payload = Object.fromEntries(STORED_FIELDS.map((field) => [field, game[field] ?? null]));
	const playTimeMinutes = wholeOrNull(fields.playTime);
	// The page falls back to the shortest and longest time, which would hide the new play time
	const playTimeChanged = playTimeMinutes !== (game.playTimeMinutes ?? null);
	return {
		...payload,
		name: fields.name.trim(),
		year: wholeOrNull(fields.year),
		playTimeMinutes,
		minPlayers: wholeOrNull(fields.minPlayers),
		maxPlayers: wholeOrNull(fields.maxPlayers),
		bggWeight: decimalOrNull(fields.weight),
		...(playTimeChanged ? { minPlayTimeMinutes: null, maxPlayTimeMinutes: null } : {}),
	};
}

function reasonOf(error) {
	try {
		return JSON.parse(error.message).reason;
	} catch {
		return null;
	}
}

const CHECK_AND_RETRY = 'Check that the app is running, then try again.';

export const saveErrorText = (error) =>
	reasonOf(error) === READ_ONLY_CODE ? READ_ONLY_REASON : `The game was not saved. ${CHECK_AND_RETRY}`;

export const removeErrorText = (removedCount) =>
	`${removedCount ? 'Not everything was removed.' : 'The game was not removed.'} ${CHECK_AND_RETRY}`;
