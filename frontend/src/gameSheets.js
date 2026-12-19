import { READ_ONLY_REASON, expansionSentence } from './gameModel.js';
import { sheetCalloutHtml, viewOnBggLink } from './gameMarkup.js';
import { esc } from './helpers.js';
import { RATING_WHOLES } from './ratingModel.js';
import { bottomSheet } from './shelfMarkup.js';
import { AGE_OPTIONS } from './ageModel.js';
import { WEIGHT_OPTIONS } from './weightModel.js';

const sheetBox = (testId, role, title, content) =>
	`<div class="scrim"><div class="modal" role="${role}" aria-modal="true" aria-labelledby="game-sheet-title" data-testid="${testId}"><h2 id="game-sheet-title">${esc(title)}</h2>${content}</div></div>`;

export const errorLine = (testId) => `<p class="err" role="alert" data-testid="${testId}" hidden></p>`;

const field = (label, name, testId, value, attributes, className = '') =>
	`<label class="${className}">${label}<input name="${name}" data-testid="${testId}" value="${esc(value)}" ${attributes} /></label>`;

const number = (min, max = null, step = null) =>
	['type="number"', `min="${min}"`, max && `max="${max}"`, step && `step="${step}"`].filter(Boolean).join(' ');

/** The six fields of a game added by hand. */
export function gameFields(game, { phone = false } = {}) {
	const keypad = (mode) => (phone ? ` inputmode="${mode}"` : '');
	const whole = (min, max) => number(min, max) + keypad('numeric');
	return [
		field('Name', 'name', 'field-name', game.name, 'type="text" required', 'full'),
		field('Year', 'year', 'field-year', game.year, whole(1900, 2100)),
		field('Play time (min)', 'playTime', 'field-time', game.playTimeMinutes, whole(0)),
		field('Min players', 'minPlayers', 'field-min-players', game.minPlayers, whole(1)),
		field('Max players', 'maxPlayers', 'field-max-players', game.maxPlayers, whole(1)),
		field(
			'Weight (1–5)',
			'weight',
			'field-weight',
			game.bggWeight,
			number(1, 5, 0.01) + keypad('decimal'),
			phone ? 'full' : ''
		),
	].join('');
}

export function editSheetHtml(game) {
	const form = [
		gameFields(game),
		errorLine('form-error'),
		'<div class="sheet-actions full"><button type="submit" class="pill primary" data-testid="edit-save">Save</button><button type="button" class="pill" data-act="close-sheet" data-testid="edit-cancel">Cancel</button></div>',
	].join('');
	return sheetBox(
		'edit-dialog',
		'dialog',
		`Edit ${game.name}`,
		`<form class="f" data-testid="edit-form" novalidate>${form}</form>`
	);
}

export function removeSheetHtml(game, note) {
	const content = `<p>${esc(note)}</p>${errorLine('remove-error')}<div class="sheet-actions"><button type="button" class="pill danger solid" data-act="confirm-remove" data-testid="confirm-remove">Remove</button><button type="button" class="pill" data-act="close-sheet" data-testid="cancel-remove">Keep it</button></div>`;
	return sheetBox('remove-dialog', 'alertdialog', `Remove ${game.name}?`, content);
}

const pill = (label, testId, act, className = 'pill', attributes = '') =>
	`<button type="button" class="${className}" data-act="${act}" data-testid="${testId}"${attributes}>${label}</button>`;

function ratingBodyHtml(state, view, callout) {
	const wholes = RATING_WHOLES.map(
		(whole) =>
			`<button type="button" aria-pressed="${state.whole === whole}" data-act="rating-whole" data-value="${whole}" data-testid="rating-whole-${whole}">${whole}</button>`
	).join('');
	const half = view.halfOffered
		? `<div class="rs"><button type="button" class="pill" aria-pressed="${view.halfOn}" data-act="rating-half" data-testid="rating-half">+ ½</button></div>`
		: '';
	return `${sheetCalloutHtml(callout, 'rating')}<div class="rv" aria-live="polite"><b data-testid="rating-value">${esc(view.valueText)}</b><span>out of 10</span></div><div class="rg opt num" role="group" aria-label="Whole number">${wholes}</div>${half}${errorLine('rating-error')}`;
}

const clearButton = (view, className) =>
	view.canClear ? pill('Clear rating', 'rating-clear', 'clear-rating', className) : '';

const saveButton = (view) =>
	pill('Save', 'rating-save', 'save-rating', 'pill primary', view.canSave ? '' : ' disabled');

/** The rating sheet: a modal on a wide page and a bottom sheet on a phone, where the close button is Cancel. */
export function ratingSheetHtml(state, view, { phone, callout = null }) {
	const body = ratingBodyHtml(state, view, callout);
	if (phone) return bottomSheet('rating-sheet', 'Your rating', body, `${clearButton(view, 'pill')}${saveButton(view)}`);
	const actions = `<div class="sheet-actions">${saveButton(view)}${pill('Cancel', 'rating-cancel', 'close-sheet')}${clearButton(view, 'pill end')}</div>`;
	return sheetBox('rating-sheet', 'dialog', 'Your rating', `${body}${actions}`);
}

function weightBodyHtml(state, callout) {
	const levels = WEIGHT_OPTIONS.map(
		({ level, text }) =>
			`<button type="button" aria-pressed="${state.level === level}" data-act="weight-level" data-value="${level}" data-testid="weight-level-${level}">${esc(text)}</button>`
	).join('');
	return `${sheetCalloutHtml(callout, 'weight')}<div class="opt" role="group" aria-label="Your weight vote">${levels}</div>${errorLine('weight-error')}`;
}

const clearVoteButton = (key, view, className) =>
	view.canClear ? pill('Clear vote', `${key}-clear`, `clear-${key}`, className) : '';

const saveVoteButton = (key, view) =>
	pill('Save', `${key}-save`, `save-${key}`, 'pill primary', view.canSave ? '' : ' disabled');

/** The weight sheet: a modal on a wide page and a bottom sheet on a phone, where the close button is Cancel. */
export function weightSheetHtml(state, view, { phone, callout = null }) {
	const body = weightBodyHtml(state, callout);
	if (phone)
		return bottomSheet(
			'weight-sheet',
			'Your weight vote',
			body,
			`${clearVoteButton('weight', view, 'pill')}${saveVoteButton('weight', view)}`
		);
	const actions = `<div class="sheet-actions">${saveVoteButton('weight', view)}${pill('Cancel', 'weight-cancel', 'close-sheet')}${clearVoteButton('weight', view, 'pill end')}</div>`;
	return sheetBox('weight-sheet', 'dialog', 'Your weight vote', `${body}${actions}`);
}

function ageBodyHtml(state, view, callout) {
	const ages = AGE_OPTIONS.map(
		(age) =>
			`<button type="button" aria-pressed="${state.age === age}" data-act="age-value" data-value="${age}" data-testid="age-value-${age}">${age}</button>`
	).join('');
	const note = view.boxNote ? `<small data-testid="age-box-note">${esc(view.boxNote)}</small>` : '';
	return `${sheetCalloutHtml(callout, 'age')}<div class="grp"><div class="mlab">Age, and up</div><div class="opt num" role="group" aria-label="Age">${ages}</div>${note}</div>${errorLine('age-error')}`;
}

/** The age sheet: a modal on a wide page and a bottom sheet on a phone, where the close button is Cancel. */
export function ageSheetHtml(state, view, { phone, callout = null }) {
	const body = ageBodyHtml(state, view, callout);
	if (phone)
		return bottomSheet(
			'age-sheet',
			'Your age vote',
			body,
			`${clearVoteButton('age', view, 'pill')}${saveVoteButton('age', view)}`
		);
	const actions = `<div class="sheet-actions">${saveVoteButton('age', view)}${pill('Cancel', 'age-cancel', 'close-sheet')}${clearVoteButton('age', view, 'pill end')}</div>`;
	return sheetBox('age-sheet', 'dialog', 'Your age vote', `${body}${actions}`);
}

export function actionsSheetHtml(game, { canEdit, expansionCount }) {
	const first = canEdit
		? '<button type="button" class="mactb" data-act="edit" data-testid="edit-game">Edit details</button>'
		: viewOnBggLink(game, 'mactb', `View on BGG<small>${READ_ONLY_REASON}</small>`);
	const expansions = expansionCount ? `<small>${expansionSentence(expansionCount)}</small>` : '';
	const body = `<div class="mact">
		${first}
		<button type="button" class="mactb danger" data-act="remove" data-testid="remove-game">Remove from shelf${expansions}</button>
	</div>`;
	return bottomSheet('actions-sheet', game.name, body);
}
