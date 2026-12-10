import { deleteGame, fetchBggExpansions, fetchGameHistory, saveExpansionFromBgg, saveGame } from './api.js';
import { coverFlag } from './coverFlag.js';
import { freshnessReader } from './freshness.js';
import {
	addExpansionErrorText,
	editPayload,
	gamePageModel,
	knownExpansionRows,
	removalOrder,
	removeErrorText,
	saveErrorText,
} from './gameModel.js';
import * as phone from './gamePhone.js';
import { actionsSheetHtml, editSheetHtml, removeSheetHtml } from './gameSheets.js';
import * as desktop from './gameView.js';
import { clearButtonLoading, setButtonLoading } from './helpers.js';
import { renderHistory } from './historyView.js';
import { currentRoute, isPhone } from './shell.js';
import { allGames, bggReachable, bggSearchEnabled, jobsStatus, shelfLoad, shelfLoadError } from './state.js';

const page = document.getElementById('page-game');
const sheetRoot = document.getElementById('game-sheet-root');
const DASHBOARD_URL = window.JOBS_DASHBOARD_URL ?? 'http://localhost:15003';
const FIRST_CONTROL = { edit: 'field-name', remove: 'cancel-remove', actions: 'sheet-close' };

let handlers;
let visit = null;
let sheet = null;

const byTestId = (container, testId) => container.querySelector(`[data-testid="${CSS.escape(testId)}"]`);

const gameById = (id) => allGames.find((game) => game.id === id) ?? null;

// What a visit has read stays with it, so a redraw asks for nothing again
const newVisit = (id) => ({
	id,
	history: null,
	historyUi: { metric: 'rating', showAll: false, tableOpen: false },
	known: null,
	adding: new Set(),
	addError: '',
});

function context(game) {
	const now = new Date();
	const refresh = jobsStatus?.refresh;
	const freshnessOf = freshnessReader(refresh, now);
	return {
		game,
		model: gamePageModel(game, allGames, { refresh, now, config: { bggReachable } }),
		dashboardUrl: DASHBOARD_URL,
		searchEnabled: bggSearchEnabled,
		known: visit.known,
		rows: visit.known?.status === 'ready' ? knownExpansionRows(visit.known.items, allGames) : [],
		addError: visit.addError,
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
		phone: isPhone(),
		isExpansion: Boolean(game.parentGameId),
		onRetry: () => {
			visit.history = null;
			loadData(game);
			drawHistory();
		},
	});
}

function drawExpansions() {
	const slot = page.querySelector('[data-slot="expansions"]');
	const game = gameById(visit.id);
	if (!slot || !game) return;
	slot.innerHTML = (isPhone() ? phone : desktop).expansionsHtml(context(game));
	for (const bggId of visit.adding) {
		const button = byTestId(slot, `add-expansion-${bggId}`);
		if (button) setButtonLoading(button, 'Adding…');
	}
}

/** Draws one section when its answer arrives, unless the owner has left the game since the request. */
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
	if (!game.bggId) return;
	if (!visit.history) {
		load('history', async () => ({ snapshots: await fetchGameHistory(game.id) }), drawHistory);
	}
	if (!game.parentGameId && bggSearchEnabled && !visit.known) {
		load('known', async () => ({ items: await fetchBggExpansions(game.bggId) }), drawExpansions);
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
	drawExpansions();
}

/** Draws the page of the game that the address names. On any other address it forgets the last visit. */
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

export function closeGameSheet() {
	if (!sheet) return;
	const { opener } = sheet;
	sheet = null;
	sheetRoot.innerHTML = '';
	byTestId(page, opener)?.focus();
}

// A write that is on its way cannot be called back, so its sheet stays until the answer
function dismissSheet() {
	if (!sheet?.busy) closeGameSheet();
}

function sheetHtml(kind, game) {
	const { model } = context(game);
	if (kind === 'edit') return editSheetHtml(game);
	return kind === 'remove' ? removeSheetHtml(game, model.removeNote) : actionsSheetHtml(game, model);
}

function openSheet(kind, control) {
	const game = gameById(visit?.id);
	if (!game) return;
	const opener = sheet?.opener ?? control.dataset.testid;
	sheet = { kind, id: game.id, opener, busy: false };
	sheetRoot.innerHTML = sheetHtml(kind, game);
	byTestId(sheetRoot, FIRST_CONTROL[kind]).focus();
}

function showSheetError(message) {
	const line = sheetRoot.querySelector('.err');
	line.textContent = message;
	line.hidden = false;
}

/** Locks the sheet while the write runs, and returns how to open it again with the failure. */
function startWrite(button, label) {
	const writing = sheet;
	const cancel = sheetRoot.querySelector('[data-act="close-sheet"]');
	writing.busy = true;
	cancel.disabled = true;
	sheetRoot.querySelector('.err').hidden = true;
	setButtonLoading(button, label);
	return (message) => {
		if (sheet !== writing) return;
		writing.busy = false;
		cancel.disabled = false;
		clearButtonLoading(button);
		showSheetError(message);
		button.focus();
	};
}

async function save(form) {
	const writing = sheet;
	const game = gameById(writing?.id);
	if (!game || writing.busy) return;
	const fields = Object.fromEntries(new FormData(form));
	if (!fields.name.trim()) {
		showSheetError('Name is required.');
		form.elements.namedItem('name').focus();
		return;
	}
	const fail = startWrite(byTestId(sheetRoot, 'edit-save'), 'Saving…');
	try {
		await saveGame(editPayload(game, fields), game.id);
	} catch (error) {
		fail(saveErrorText(error));
		return;
	}
	if (sheet === writing) closeGameSheet();
	await handlers.onRefresh();
}

async function remove(button) {
	const writing = sheet;
	const game = gameById(writing?.id);
	if (!game || writing.busy) return;
	const fail = startWrite(button, 'Removing…');
	let removed = 0;
	try {
		for (const id of removalOrder(game, allGames)) {
			await deleteGame(id);
			removed += 1;
		}
	} catch {
		await handlers.onRefresh();
		fail(removeErrorText(removed));
		return;
	}
	if (sheet === writing) closeGameSheet();
	if (currentRoute().gameId === game.id) window.location.hash = '#/shelf';
	await handlers.onRefresh();
}

async function addExpansion(bggId) {
	const asked = visit;
	if (asked.adding.has(bggId)) return;
	asked.adding.add(bggId);
	asked.addError = '';
	drawExpansions();
	try {
		await saveExpansionFromBgg(bggId, asked.id);
		await handlers.onRefresh();
	} catch (error) {
		asked.addError = addExpansionErrorText(error);
	}
	asked.adding.delete(bggId);
	if (visit === asked) keepingFocus(drawExpansions);
}

const ACTIONS = {
	retry: () => handlers.onRetry(),
	add: (control) => addExpansion(Number(control.dataset.value)),
	edit: (control) => openSheet('edit', control),
	remove: (control) => openSheet('remove', control),
	actions: (control) => openSheet('actions', control),
	'close-sheet': () => dismissSheet(),
	'confirm-remove': (control) => remove(control),
};

function onClick(event) {
	// A confirm sheet holds no form, so a click beside it closes it
	if (sheet?.kind === 'remove' && event.target.matches('.scrim')) {
		dismissSheet();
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
	if (!sheet) return;
	if (event.key === 'Escape') dismissSheet();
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
