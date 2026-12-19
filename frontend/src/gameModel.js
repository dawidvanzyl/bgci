import { staleReason } from './freshness.js';
import { decimalOrNull, wholeOrNull } from './helpers.js';
import { ratingCountText } from './ratingCount.js';
import { ageVoteText, boxAgeNote } from './ageModel.js';
import { relativeDate } from './relativeDate.js';
import { timeToNextRun } from './relativeTime.js';
import { VALUE_NAMES, statusCallout, valueSends } from './sendStatusModel.js';
import { playTimeOf } from './shelfFilters.js';
import { weightLevel, weightText, weightTooltipText, weightVoteText } from './weightLevels.js';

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

function calloutOf(game, status, staleText, bggReachable) {
	if (status.key === 'failed') return { kind: 'failed' };
	const valueCallout = statusCallout(valueSends(game), { bggReachable });
	if (valueCallout?.kind === 'failed') return valueCallout;
	if (status.key === 'pending') {
		return { kind: 'pending', text: `${PENDING_TEXT} ${pendingWaitText(bggReachable)}` };
	}
	if (valueCallout) return valueCallout;
	return staleText ? { kind: 'stale', text: staleText } : null;
}

const NO_VOTES_TEXT = 'No BGG votes yet';

const cell = (key, label, value, { note = null, phoneNote = note, title = null, noVotes = false } = {}) => ({
	key,
	label,
	value,
	note,
	phoneNote,
	title,
	noVotes,
});

function ratingCell(game, now) {
	if (game.bggRating == null) return null;
	const updatedToday = Boolean(game.lastChangedAt) && relativeDate(game.lastChangedAt, now) === 'today';
	const count = game.bggRatingCount == null ? null : ratingCountText(game.bggRatingCount);
	const note = [count, updatedToday ? 'updated today' : null].filter(Boolean).join(' · ');
	return cell('rating', 'Rating', Number(game.bggRating).toFixed(1), { note: note || null, phoneNote: count });
}

function weightCell({ bggWeight }) {
	if (bggWeight == null) return null;
	return cell('weight', 'Weight', weightText(bggWeight), {
		note: weightLevel(bggWeight).label,
		title: weightTooltipText(bggWeight),
	});
}

function boxPlayersNote({ minPlayers, maxPlayers }) {
	if (!minPlayers) return null;
	const range = !maxPlayers || maxPlayers === minPlayers ? `${minPlayers}` : `${minPlayers}–${maxPlayers}`;
	return `The box says ${range}`;
}

function playersCell(game) {
	const counts = game.bggBestPlayerCounts ?? [];
	const note = boxPlayersNote(game);
	if (!counts.length) return cell('players', 'Player count', NO_VOTES_TEXT, { note, noVotes: true });
	return cell('players', 'Player count', `Best with ${counts.join(', ')}`, { note });
}

function ageCell(game) {
	const note = boxAgeNote(game);
	if (game.bggCommunityAge == null) return cell('age', 'Age', NO_VOTES_TEXT, { note, noVotes: true });
	return cell('age', 'Age', `${game.bggCommunityAge} and up`, { note });
}

/** The BGG values of a game page. A game added by hand has none. */
export function bggTable(game, now) {
	if (!game.bggId) return null;
	return { cells: [ratingCell(game, now), weightCell(game), playersCell(game), ageCell(game)].filter(Boolean) };
}

const YOURS_EMPTY_TEXT = 'You have not rated or voted on this game yet.';

/** A rating of a whole number or a half shows with one decimal. Any other rating shows as it is. */
export function ratingText(rating) {
	const value = Number(rating);
	return Number.isInteger(value * 2) ? value.toFixed(1) : String(value);
}

const yoursCell = (key, label, value, control = null, chip = null) => ({ key, label, value, control, chip });

const PENDING_CHIP = { key: 'pending', word: 'Pending' };

const FAILED_CHIP = { key: 'failed', word: 'Failed' };

const VALUE_FIELDS = {
	rating: { value: 'ownerRating', status: 'ownerRatingStatus', text: ratingText },
	weight: { value: 'ownerWeightVote', status: 'ownerWeightStatus', text: weightVoteText },
	age: { value: 'ownerAgeVote', status: 'ownerAgeStatus', text: ageVoteText },
};

const hasValueOrSend = (game, key) => game[VALUE_FIELDS[key].value] != null || game[VALUE_FIELDS[key].status] != null;

/** A rating, a weight vote or an age vote: its value with a Change control, Cleared with its chip, or + Add yours beside another value. */
function valueYoursCell(game, key, other, open) {
	const field = VALUE_FIELDS[key];
	const label = VALUE_NAMES[key].short;
	const value = game[field.value];
	const chip = { pending: PENDING_CHIP, failed: FAILED_CHIP }[game[field.status]] ?? null;
	if (value != null) return yoursCell(key, label, field.text(value), 'change', chip);
	if (chip) return yoursCell(key, label, 'Cleared', null, chip);
	return other || open ? yoursCell(key, label, '+ Add yours', 'add') : null;
}

/**
 * My values of a game page. A game added by hand has none. A value I do not have is left out with its heading, except
 * the rating and the weight vote, which offer `+ Add yours` beside another value or when the table was opened from the line.
 */
export function yoursTable(game, { open = false } = {}) {
	if (!game.bggId) return null;
	const counts = game.ownerBestPlayerCounts ?? [];
	const held = {
		rating: hasValueOrSend(game, 'rating'),
		weight: hasValueOrSend(game, 'weight'),
		players: counts.length > 0,
		age: hasValueOrSend(game, 'age'),
	};
	const besides = (key) => Object.entries(held).some(([other, has]) => other !== key && has);
	const cells = [
		valueYoursCell(game, 'rating', besides('rating'), open),
		valueYoursCell(game, 'weight', besides('weight'), open),
		held.players ? yoursCell('players', 'Player count', `Best with ${counts.join(', ')}`) : null,
		valueYoursCell(game, 'age', besides('age'), open),
	].filter(Boolean);
	return { cells, emptyText: cells.length ? null : YOURS_EMPTY_TEXT, addYours: cells.length === 0 };
}

/** The line under the name: the year and the play time, each left out when it has no value. */
export function gameLine(game) {
	const playTime = playTimeOf(game);
	return [game.year, playTime ? `${playTime} min` : null].filter(Boolean).join(' • ');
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

export function gamePageModel(game, games, { refresh, now, config, yoursOpen = false }) {
	const status = gameStatus(game);
	const reason = staleReason(game, refresh, now);
	const staleText = reason ? STALE_TEXTS[reason] : null;
	const ownedExpansions = ownedExpansionsOf(game, games);
	return {
		parent: games.find((candidate) => candidate.id === game.parentGameId) ?? null,
		ownedExpansions,
		expansionCount: ownedExpansions.length,
		status,
		callout: calloutOf(game, status, staleText, config.bggReachable),
		bggTable: bggTable(game, now),
		yoursTable: yoursTable(game, { open: yoursOpen }),
		line: gameLine(game),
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

const AGE_CLEAR_REACHED_BGG_CODE = 'age-clear-reached-bgg';

const AGE_CANCEL_REFUSED =
	'The change was not cancelled. BGG already has part of it, so it will be sent again by itself.';

export const valueErrorText = (key, clearing) =>
	`The ${VALUE_NAMES[key].long} was not ${clearing ? 'cleared' : 'saved'}. ${CHECK_AND_RETRY}`;

export const sendErrorText = (kind, error) =>
	kind === 'cancel' && reasonOf(error) === AGE_CLEAR_REACHED_BGG_CODE
		? AGE_CANCEL_REFUSED
		: `The change was not ${kind === 'retry' ? 'retried' : 'cancelled'}. ${CHECK_AND_RETRY}`;

export const saveErrorText = (error) =>
	reasonOf(error) === READ_ONLY_CODE ? READ_ONLY_REASON : `The game was not saved. ${CHECK_AND_RETRY}`;

export const removeErrorText = (removedCount) =>
	`${removedCount ? 'Not everything was removed.' : 'The game was not removed.'} ${CHECK_AND_RETRY}`;
