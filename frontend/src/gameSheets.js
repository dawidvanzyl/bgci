import { READ_ONLY_REASON, expansionSentence } from './gameModel.js';
import { esc } from './helpers.js';
import { bottomSheet } from './shelfMarkup.js';

const sheetBox = (testId, role, title, content) =>
	`<div class="scrim"><div class="modal" role="${role}" aria-modal="true" aria-labelledby="game-sheet-title" data-testid="${testId}"><h2 id="game-sheet-title">${esc(title)}</h2>${content}</div></div>`;

export const errorLine = (testId) => `<p class="err" role="alert" data-testid="${testId}" hidden></p>`;

const field = (label, name, testId, value, attributes, className = '') =>
	`<label class="${className}">${label}<input name="${name}" data-testid="${testId}" value="${esc(value)}" ${attributes} /></label>`;

const number = (min, max = null, step = null) =>
	['type="number"', `min="${min}"`, max && `max="${max}"`, step && `step="${step}"`].filter(Boolean).join(' ');

/** The six fields of a game added by hand. The phone sheet that adds one gives the weight the full width. */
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

export function actionsSheetHtml(game, { canEdit, expansionCount }) {
	const locked = canEdit ? '' : ' disabled';
	const reason = canEdit ? '' : `<small>${READ_ONLY_REASON}</small>`;
	const expansions = expansionCount ? `<small>${expansionSentence(expansionCount)}</small>` : '';
	const body = `<div class="mact">
		<button type="button" class="mactb" data-act="edit" data-testid="edit-game"${locked}>Edit details${reason}</button>
		<button type="button" class="mactb danger" data-act="remove" data-testid="remove-game">Remove from shelf${expansions}</button>
	</div>`;
	return bottomSheet('actions-sheet', game.name, body);
}
