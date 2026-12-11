import { addFromBgg, addGame, searchBgg } from './api.js';
import { addFailureText, alreadyOwnedMessage, canSearch, handAddPayload, resultRows } from './findModel.js';
import * as phone from './findPhone.js';
import * as desktop from './findView.js';
import { shelfBanner } from './freshness.js';
import { clearButtonLoading, setButtonLoading } from './helpers.js';
import { currentRoute, isPhone } from './shell.js';
import {
	allGames,
	bggConfigured,
	bggReachable,
	bggSearchEnabled,
	jobsStatus,
	shelfLoad,
	shelfLoadError,
} from './state.js';

const SEARCH_DELAY_MS = 400;

const page = document.getElementById('page-find');
const head = page.querySelector('[data-slot="find-head"]');
const results = page.querySelector('[data-slot="find-results"]');
const manual = page.querySelector('[data-slot="find-manual"]');
const sheetRoot = document.getElementById('find-sheet-root');

let handlers;
let searchTimer = null;
// Kept between visits, so the owner finds the last search again
const ui = {
	query: '',
	results: null,
	searching: false,
	searchError: '',
	addError: '',
	adding: new Set(),
	searchSeq: 0,
	manualLayout: null,
};

const byTestId = (container, testId) => container.querySelector(`[data-testid="${CSS.escape(testId)}"]`);

const onFind = () => currentRoute().tab === 'find';

const layout = () => (isPhone() ? phone : desktop);

function context() {
	const config = { bggConfigured, bggReachable };
	return {
		load: shelfLoad,
		error: shelfLoadError,
		banner: shelfLoad === 'ready' ? shelfBanner(config, jobsStatus, new Date()) : null,
		searchEnabled: bggSearchEnabled,
		query: ui.query,
		searching: ui.searching,
		searchError: ui.searchError,
		addError: ui.addError,
		rows: ui.results && resultRows(ui.results, allGames),
	};
}

function keepingFocus(draw) {
	const focused = document.activeElement;
	const testId = page.contains(focused) ? focused.dataset.testid : null;
	const selection = testId && focused.matches('input') ? [focused.selectionStart, focused.selectionEnd] : null;
	draw();
	if (!testId || focused.isConnected) return;
	const target = byTestId(page, testId);
	target?.focus({ preventScroll: true });
	if (selection) target?.setSelectionRange(...selection);
}

function fillResults(ctx) {
	results.innerHTML = layout().resultsHtml(ctx);
	for (const bggId of ui.adding) {
		const button = byTestId(results, `add-result-${bggId}`);
		if (button) setButtonLoading(button, 'Adding…');
	}
}

/** Draws only what answers the search, so the search box keeps what is being typed. */
function drawResults() {
	if (onFind()) keepingFocus(() => fillResults(context()));
}

// The hand form is drawn once and then left alone, so a redraw never loses what the owner typed
function drawManual() {
	if (shelfLoad !== 'ready') {
		manual.replaceChildren();
		ui.manualLayout = null;
		return;
	}
	const next = isPhone() ? 'phone' : 'desktop';
	if (ui.manualLayout === next) return;
	manual.innerHTML = layout().manualHtml();
	ui.manualLayout = next;
}

export function renderFind() {
	if (!onFind()) {
		for (const slot of [head, results, manual]) slot.replaceChildren();
		ui.manualLayout = null;
		return;
	}
	const ctx = context();
	keepingFocus(() => {
		head.innerHTML = layout().headHtml(ctx);
		fillResults(ctx);
		drawManual();
	});
}

function clearSearch(query) {
	clearTimeout(searchTimer);
	Object.assign(ui, { query, results: null, searching: false, searchError: '', addError: '' });
	ui.searchSeq += 1;
}

async function search() {
	const seq = ui.searchSeq;
	ui.searching = true;
	drawResults();
	let answer;
	try {
		answer = { results: await searchBgg(ui.query.trim()) };
	} catch (error) {
		answer = { searchError: error.message };
	}
	if (seq !== ui.searchSeq) return;
	Object.assign(ui, answer, { searching: false });
	drawResults();
}

function onInput(event) {
	if (event.target.dataset.act !== 'search') return;
	clearSearch(event.target.value);
	drawResults();
	if (canSearch(ui.query)) searchTimer = setTimeout(search, SEARCH_DELAY_MS);
}

async function openNewGame(id) {
	await handlers.onRefresh();
	window.location.hash = `#/game/${id}`;
}

async function addResult(bggId) {
	if (ui.adding.has(bggId)) return;
	const owned = allGames.find((game) => game.bggId === bggId);
	if (owned) {
		ui.addError = alreadyOwnedMessage(owned.name);
		drawResults();
		return;
	}
	ui.adding.add(bggId);
	ui.addError = '';
	drawResults();
	let added;
	try {
		added = await addFromBgg(bggId);
	} catch (error) {
		ui.adding.delete(bggId);
		const row = context().rows?.find((candidate) => candidate.bggId === bggId);
		ui.addError = addFailureText(error, { expansion: Boolean(row?.isExpansion) });
		drawResults();
		// The disabled button gave up the focus
		if (document.activeElement === document.body) byTestId(results, `add-result-${bggId}`)?.focus();
		return;
	}
	ui.adding.delete(bggId);
	clearSearch('');
	await openNewGame(added.id);
}

const sheetOpen = () => sheetRoot.childElementCount > 0;

export function closeFindSheet() {
	if (!sheetOpen()) return;
	sheetRoot.replaceChildren();
	byTestId(page, 'open-manual')?.focus();
}

function openSheet() {
	sheetRoot.innerHTML = phone.manualSheetHtml();
	byTestId(sheetRoot, 'field-name').focus();
}

// The owner cannot close the sheet while its add runs, so a failure has a form to show in
function dismissSheet() {
	if (!byTestId(sheetRoot, 'sheet-close').disabled) closeFindSheet();
}

function showFormError(form, message) {
	const line = form.querySelector('.err');
	line.textContent = message;
	line.hidden = !message;
}

async function addByHand(form) {
	const button = byTestId(isPhone() ? sheetRoot : manual, 'manual-save');
	if (button.disabled) return;
	const fields = Object.fromEntries(new FormData(form));
	if (!fields.name.trim()) {
		showFormError(form, 'Name is required.');
		form.elements.namedItem('name').focus();
		return;
	}
	const close = byTestId(sheetRoot, 'sheet-close');
	showFormError(form, '');
	setButtonLoading(button, 'Adding…');
	if (close) close.disabled = true;
	let id;
	try {
		id = await addGame(handAddPayload(fields));
	} catch (error) {
		clearButtonLoading(button);
		if (close) close.disabled = false;
		if (form.isConnected) {
			showFormError(form, addFailureText(error));
			button.focus();
		} else {
			// The form went away with a change of page or layout
			ui.addError = addFailureText(error);
			drawResults();
		}
		return;
	}
	clearButtonLoading(button);
	form.reset();
	closeFindSheet();
	await openNewGame(id);
}

const ACTIONS = {
	add: (control) => addResult(Number(control.dataset.value)),
	'open-manual': () => openSheet(),
	// The sheet holds a form, so a click on the backdrop does not close it
	'close-sheet': (control) => {
		if (!control.matches('.msback')) dismissSheet();
	},
};

function onClick(event) {
	const control = event.target.closest('button[data-act], .msback');
	if (control) ACTIONS[control.dataset.act](control);
}

function onSubmit(event) {
	event.preventDefault();
	addByHand(event.target);
}

function keepFocusInside(event) {
	const controls = [...sheetRoot.querySelectorAll('button:not(:disabled), input:not(:disabled)')];
	const first = controls[0];
	const last = controls[controls.length - 1];
	const inside = sheetRoot.contains(document.activeElement);
	const edge = event.shiftKey ? first : last;
	if (inside && document.activeElement !== edge) return;
	event.preventDefault();
	(event.shiftKey ? last : first)?.focus();
}

function onKeydown(event) {
	if (!sheetOpen()) return;
	if (event.key === 'Escape') dismissSheet();
	else if (event.key === 'Tab') keepFocusInside(event);
}

// An image that does not load leaves the initials tile behind it
function onImageError(event) {
	if (event.target.matches('.art img')) event.target.remove();
}

export function initFindScreen(callbacks) {
	handlers = callbacks;
	for (const root of [page, sheetRoot]) {
		root.addEventListener('click', onClick);
		root.addEventListener('submit', onSubmit);
	}
	page.addEventListener('input', onInput);
	page.addEventListener('error', onImageError, true);
	document.addEventListener('keydown', onKeydown);
}
