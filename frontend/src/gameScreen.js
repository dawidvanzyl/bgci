import { cancelSend, deleteGame, fetchGameHistory, retrySend, saveGame, saveRating } from './api.js';
import { coverFlag } from './coverFlag.js';
import { freshnessReader } from './freshness.js';
import {
	editPayload,
	gamePageModel,
	ratingErrorText,
	removalOrder,
	removeErrorText,
	saveErrorText,
	sendErrorText,
} from './gameModel.js';
import * as phone from './gamePhone.js';
import { actionsSheetHtml, editSheetHtml, ratingSheetHtml, removeSheetHtml } from './gameSheets.js';
import * as desktop from './gameView.js';
import { clearButtonLoading, setButtonLoading } from './helpers.js';
import { renderHistory } from './historyView.js';
import {
	clearPayload,
	pickWhole,
	ratingPayload,
	ratingSheetState,
	ratingSheetView,
	toggleHalf,
} from './ratingModel.js';
import { DASHBOARD_URL } from './runtimeConfig.js';
import { focusTargetAfterRedraw, sheetCallout, valueSends } from './sendStatusModel.js';
import { currentRoute, isPhone } from './shell.js';
import { allGames, bggReachable, jobsStatus, shelfLoad, shelfLoadError } from './state.js';
import { createSheetSlot } from './writeReports.js';

const page = document.getElementById('page-game');
const sheetRoot = document.getElementById('game-sheet-root');
const FIRST_CONTROL = {
	edit: () => 'field-name',
	remove: () => 'cancel-remove',
	actions: () => 'sheet-close',
	rating: (sheet) => (sheet.rating.whole == null ? 'rating-whole-1' : `rating-whole-${sheet.rating.whole}`),
};

let handlers;
let visit = null;

const byTestId = (container, testId) => container.querySelector(`[data-testid="${CSS.escape(testId)}"]`);

const gameById = (id) => allGames.find((game) => game.id === id) ?? null;

// A sheet keeps its elements, so one that comes back still holds what the owner typed
const sheets = createSheetSlot({
	show: (sheet) => sheetRoot.replaceChildren(...sheet.elements),
	clear: (sheet) => {
		sheetRoot.replaceChildren();
		byTestId(page, sheet.opener)?.focus();
	},
});

// What a visit has read stays with it, so a redraw asks for nothing again
const newVisit = (id) => ({
	id,
	history: null,
	historyUi: { metric: 'all', selected: null, showAll: false, tableOpen: false },
	creditsOpen: new Set(),
	yoursOpen: false,
});

function context(game) {
	const now = new Date();
	const refresh = jobsStatus?.refresh;
	const freshnessOf = freshnessReader(refresh, now);
	return {
		game,
		model: gamePageModel(game, allGames, { refresh, now, config: { bggReachable }, yoursOpen: visit.yoursOpen }),
		dashboardUrl: DASHBOARD_URL,
		creditsOpen: visit.creditsOpen,
		flagOf: (candidate) => coverFlag(candidate, freshnessOf(candidate)),
	};
}

function keepingFocus(draw) {
	const focused = document.activeElement;
	const testId = page.contains(focused) ? focused.dataset.testid : null;
	draw();
	if (testId) byTestId(page, testId)?.focus({ preventScroll: true });
}

function drawHistory() {
	const section = byTestId(page, 'history-section');
	const game = gameById(visit.id);
	if (!section || !game || !visit.history) return;
	renderHistory(section, visit.history, visit.historyUi, {
		name: game.name,
		phone: isPhone(),
		isExpansion: Boolean(game.parentGameId),
		onRetry: () => {
			visit.history = null;
			loadData(game);
			drawHistory();
		},
	});
}

async function load(key, request, draw) {
	const asked = visit;
	asked[key] = { status: 'loading' };
	let answer;
	try {
		answer = { status: 'ready', ...(await request()) };
	} catch {
		answer = { status: 'error' };
	}
	asked[key] = answer;
	if (visit === asked) keepingFocus(draw);
}

function loadData(game) {
	if (game.bggId && !visit.history) {
		load('history', async () => ({ snapshots: await fetchGameHistory(game.id) }), drawHistory);
	}
}

function draw() {
	const layout = isPhone() ? phone : desktop;
	if (shelfLoad === 'loading') {
		page.innerHTML = layout.loadingHtml();
		return;
	}
	if (shelfLoad === 'error') {
		page.innerHTML = layout.errorHtml(shelfLoadError);
		return;
	}
	const game = gameById(visit.id);
	if (!game) {
		page.innerHTML = layout.goneHtml();
		return;
	}
	page.innerHTML = layout.pageHtml(context(game));
	loadData(game);
	drawHistory();
}

export function renderGame() {
	const { gameId } = currentRoute();
	if (!gameId) {
		visit = null;
		return;
	}
	if (visit?.id !== gameId) {
		visit = newVisit(gameId);
		window.scrollTo(0, 0);
	}
	keepingFocus(draw);
}

export const closeGameSheet = () => sheets.close();

function sheetHtml(kind, game, rating) {
	const { model } = context(game);
	if (kind === 'edit') return editSheetHtml(game);
	if (kind === 'remove') return removeSheetHtml(game, model.removeNote);
	if (kind === 'rating') {
		const send = valueSends(game).find((candidate) => candidate.key === 'rating');
		const callout = sheetCallout(send, { phone: isPhone() });
		return ratingSheetHtml(rating, ratingSheetView(rating, game), { phone: isPhone(), callout });
	}
	return actionsSheetHtml(game, model);
}

function sheetElements(kind, game, rating) {
	const template = document.createElement('template');
	template.innerHTML = sheetHtml(kind, game, rating);
	return [...template.content.children];
}

function openSheet(kind, control) {
	const game = gameById(visit?.id);
	if (!game) return;
	const opener = sheets.current()?.opener ?? control.dataset.testid;
	const rating = kind === 'rating' ? ratingSheetState(game) : null;
	const sheet = { kind, id: game.id, opener, busy: false, rating, elements: sheetElements(kind, game, rating) };
	sheets.open(sheet);
	byTestId(sheetRoot, FIRST_CONTROL[kind](sheet)).focus();
}

function showSheetError(message) {
	const line = sheetRoot.querySelector('.err');
	line.textContent = message;
	line.hidden = false;
}

/** Locks the sheet while the write runs, and returns how the write ends. */
function startWrite(button, label) {
	const write = sheets.startWrite();
	const cancel = sheetRoot.querySelector('[data-act="close-sheet"]');
	cancel.disabled = true;
	sheetRoot.querySelector('.err').hidden = true;
	setButtonLoading(button, label);
	return {
		succeed: write.succeed,
		fail: (message) => {
			write.fail();
			cancel.disabled = false;
			clearButtonLoading(button);
			showSheetError(message);
			button.focus();
		},
	};
}

async function save(form) {
	const sheet = sheets.current();
	const game = gameById(sheet?.id);
	if (!game || sheet.busy) return;
	const fields = Object.fromEntries(new FormData(form));
	if (!fields.name.trim()) {
		showSheetError('Name is required.');
		form.elements.namedItem('name').focus();
		return;
	}
	const write = startWrite(byTestId(sheetRoot, 'edit-save'), 'Saving…');
	try {
		await saveGame(editPayload(game, fields), game.id);
	} catch (error) {
		write.fail(saveErrorText(error));
		return;
	}
	write.succeed();
	await handlers.onRefresh();
}

async function remove(button) {
	const sheet = sheets.current();
	const game = gameById(sheet?.id);
	if (!game || sheet.busy) return;
	const write = startWrite(button, 'Removing…');
	let removed = 0;
	try {
		for (const id of removalOrder(game, allGames)) {
			await deleteGame(id);
			removed += 1;
		}
	} catch {
		await handlers.onRefresh();
		write.fail(removeErrorText(removed));
		return;
	}
	write.succeed();
	if (currentRoute().gameId === game.id) window.location.hash = '#/shelf';
	await handlers.onRefresh();
}

function redrawRatingSheet(sheet, game) {
	const focused = document.activeElement?.dataset.testid;
	sheet.elements = sheetElements('rating', game, sheet.rating);
	sheetRoot.replaceChildren(...sheet.elements);
	(byTestId(sheetRoot, focused ?? '') ?? byTestId(sheetRoot, FIRST_CONTROL.rating(sheet))).focus();
}

function changeRating(change) {
	const sheet = sheets.current();
	const game = gameById(sheet?.id);
	if (!game || sheet.busy) return;
	sheet.rating = change(sheet.rating);
	redrawRatingSheet(sheet, game);
}

async function writeRating(button, payload, label, clearing) {
	const sheet = sheets.current();
	const game = gameById(sheet?.id);
	if (!game || sheet.busy || !payload) return;
	const write = startWrite(button, label);
	try {
		await saveRating(game.id, payload);
	} catch {
		write.fail(ratingErrorText(clearing));
		return;
	}
	write.succeed();
	await handlers.onRefresh();
	restoreFocus();
}

function restoreFocus() {
	const active = document.activeElement;
	if (active && active !== document.body && page.contains(active)) return;
	const target = focusTargetAfterRedraw('rating', (testId) => byTestId(page, testId));
	if (target) byTestId(page, target).focus({ preventScroll: true });
}

function showPageSendError(control, message) {
	const callout = control.closest('.callout');
	callout.querySelectorAll('button').forEach((button) => clearButtonLoading(button));
	callout.nextElementSibling?.matches('[data-testid="values-send-error"]') && callout.nextElementSibling.remove();
	const error = document.createElement('div');
	error.className = 'callout fail';
	error.setAttribute('role', 'alert');
	error.dataset.testid = 'values-send-error';
	error.textContent = message;
	callout.after(error);
	control.focus();
}

const SEND_ACTIONS = {
	retry: { call: retrySend, label: 'Retrying…' },
	cancel: { call: cancelSend, label: 'Cancelling…' },
};

async function sendAction(control, kind) {
	const inSheet = sheetRoot.contains(control);
	const sheet = inSheet ? sheets.current() : null;
	const game = gameById(inSheet ? sheet?.id : visit?.id);
	if (!game || sheet?.busy) return;
	const { call, label } = SEND_ACTIONS[kind];
	if (inSheet) {
		const write = startWrite(control, label);
		try {
			await call(game.id, 'rating');
		} catch {
			write.fail(sendErrorText(kind));
			return;
		}
		write.succeed();
	} else {
		page.querySelectorAll('.callout .acts button').forEach((button) => (button.disabled = true));
		setButtonLoading(control, label);
		try {
			await call(game.id, 'rating');
		} catch {
			page.querySelectorAll('.callout .acts button').forEach((button) => (button.disabled = false));
			showPageSendError(control, sendErrorText(kind));
			return;
		}
	}
	await handlers.onRefresh();
	restoreFocus();
}

function openYoursTable() {
	visit.yoursOpen = true;
	keepingFocus(draw);
	byTestId(page, 'yours-rating-add')?.focus();
}

function toggleCredits(role) {
	const open = visit.creditsOpen;
	if (open.has(role)) open.delete(role);
	else open.add(role);
	keepingFocus(draw);
}

const ACTIONS = {
	credits: (control) => toggleCredits(control.dataset.value),
	retry: () => handlers.onRetry(),
	edit: (control) => openSheet('edit', control),
	remove: (control) => openSheet('remove', control),
	actions: (control) => openSheet('actions', control),
	'close-sheet': () => sheets.dismiss(),
	'confirm-remove': (control) => remove(control),
	rate: (control) => openSheet('rating', control),
	'add-yours': () => openYoursTable(),
	'retry-send': (control) => sendAction(control, 'retry'),
	'cancel-send': (control) => sendAction(control, 'cancel'),
	'rating-whole': (control) => changeRating((state) => pickWhole(state, Number(control.dataset.value))),
	'rating-half': () => changeRating(toggleHalf),
	'save-rating': (control) => writeRating(control, ratingPayload(sheets.current().rating), 'Saving…', false),
	'clear-rating': (control) => writeRating(control, clearPayload(), 'Clearing…', true),
};

function onClick(event) {
	// A confirm sheet holds no form, so a click beside it closes it
	if (sheets.current()?.kind === 'remove' && event.target.matches('.scrim')) {
		sheets.dismiss();
		return;
	}
	const control = event.target.closest('[data-act]');
	if (control) ACTIONS[control.dataset.act](control);
}

function onSubmit(event) {
	event.preventDefault();
	save(event.target);
}

function keepFocusInside(event) {
	const controls = [...sheetRoot.querySelectorAll('button:not(:disabled), input:not(:disabled), a[href]')];
	const first = controls[0];
	const last = controls[controls.length - 1];
	const inside = sheetRoot.contains(document.activeElement);
	const edge = event.shiftKey ? first : last;
	if (inside && document.activeElement !== edge) return;
	event.preventDefault();
	(event.shiftKey ? last : first)?.focus();
}

function onKeydown(event) {
	if (!sheets.current()) return;
	if (event.key === 'Escape') sheets.dismiss();
	else if (event.key === 'Tab') keepFocusInside(event);
}

// An image that does not load leaves the initials tile behind it
function onImageError(event) {
	if (event.target.matches('.art img')) event.target.remove();
}

export function initGameScreen(callbacks) {
	handlers = callbacks;
	page.addEventListener('click', onClick);
	page.addEventListener('error', onImageError, true);
	sheetRoot.addEventListener('click', onClick);
	sheetRoot.addEventListener('submit', onSubmit);
	document.addEventListener('keydown', onKeydown);
}
