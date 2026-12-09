import { coverFlag } from './coverFlag.js';
import { freshnessLine, freshnessReader, shelfBanner } from './freshness.js';
import { clearAll, clearFilters, removeFilter, toggleLevel } from './shelfFilters.js';
import * as phone from './shelfPhone.js';
import * as desktop from './shelfView.js';
import { isPhone } from './shell.js';
import { allGames, bggConfigured, bggReachable, jobsStatus, shelfLoad, shelfLoadError, shelfUi } from './state.js';

const page = document.getElementById('page-shelf');
const head = document.getElementById('shelf-head');
const controls = document.getElementById('shelf-controls');
const body = document.getElementById('shelf-body');
const sheetRoot = document.getElementById('sheet-root');
const GAME_LINK = '#/game/';

let handlers;
let sheet = null;

function context() {
	const now = new Date();
	const config = { bggConfigured, bggReachable };
	const freshnessOf = freshnessReader(jobsStatus?.refresh, now);
	return {
		games: allGames,
		ui: shelfUi,
		load: shelfLoad,
		error: shelfLoadError,
		now,
		flagOf: (game) => coverFlag(game, freshnessOf(game)),
		freshness: shelfLoad === 'ready' ? freshnessLine(config, jobsStatus?.refresh, now) : '',
		banner: shelfLoad === 'ready' ? shelfBanner(config, jobsStatus, now) : null,
	};
}

const byTestId = (container, testId) => container.querySelector(`[data-testid="${CSS.escape(testId)}"]`);

/** Draws again and gives the focus back to the control that had it. */
function keepingFocus(draw) {
	const focused = document.activeElement;
	const container = [head, controls, body, sheetRoot].find((candidate) => candidate.contains(focused));
	const testId = container && focused.dataset.testid;
	const selection = testId && focused.matches('input') ? [focused.selectionStart, focused.selectionEnd] : null;
	draw();
	if (!testId) return;
	const target = byTestId(container, testId);
	if (!target) return;
	// A control that became disabled cannot take the focus, and an open sheet must keep it
	const next = target.disabled ? byTestId(container, 'filters-done') : target;
	next?.focus({ preventScroll: true });
	if (selection) next.setSelectionRange(...selection);
}

function drawSheet(ctx) {
	const scroll = sheetRoot.querySelector('.mshb')?.scrollTop ?? 0;
	let html = '';
	if (sheet && isPhone()) {
		html = sheet.kind === 'filters' ? phone.filterSheetHtml(ctx) : phone.familySheetHtml(ctx, sheet.id);
	}
	if (!html) sheet = null;
	sheetRoot.innerHTML = html;
	const sheetBody = sheetRoot.querySelector('.mshb');
	if (sheetBody) sheetBody.scrollTop = scroll;
}

export function renderShelf() {
	const ctx = context();
	keepingFocus(() => {
		const layout = isPhone() ? phone : desktop;
		head.innerHTML = layout.headHtml(ctx);
		controls.innerHTML = isPhone() ? '' : desktop.controlsHtml(ctx);
		body.innerHTML = layout.bodyHtml(ctx, sheet?.id);
		drawSheet(ctx);
	});
}

/** Draws only the games, so the search box keeps what is being typed. */
function renderResults() {
	body.innerHTML = (isPhone() ? phone : desktop).bodyHtml(context());
}

export function closeSheet() {
	if (!sheet) return;
	const { opener } = sheet;
	sheet = null;
	renderShelf();
	byTestId(page, opener)?.focus();
}

function openSheet(next, control) {
	sheet = { ...next, opener: control.dataset.testid };
	renderShelf();
	const first = sheet?.kind === 'filters' ? 'filters-done' : 'sheet-close';
	byTestId(sheetRoot, first)?.focus();
}

const numberOrNull = (value) => (value === '' ? null : Number(value));

const viewKey = () => (isPhone() ? 'phoneView' : 'desktopView');

const CHANGES = {
	sort: (value) => ({ sort: value }),
	players: (value) => ({ players: numberOrNull(value) }),
	time: (value) => ({ time: numberOrNull(value) }),
	source: (value) => ({ source: value }),
	mode: (value) => ({ mode: value }),
	view: (value) => ({ [viewKey()]: value }),
	'view-toggle': () => ({ phoneView: shelfUi.phoneView === 'list' ? 'covers' : 'list' }),
	'families-all': () => ({ mode: shelfUi.mode === 'families' ? 'base' : 'families' }),
	level: (value) => toggleLevel(shelfUi, value),
	unset: (value) => removeFilter(shelfUi, value),
	'clear-filters': () => clearFilters(shelfUi),
	'clear-all': () => clearAll(shelfUi),
	family: (value, control) => {
		const open = new Set(shelfUi.open);
		if (control.getAttribute('aria-expanded') === 'true') open.delete(value);
		else open.add(value);
		return { open };
	},
};

function openLinkedGame(event, link) {
	if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return;
	event.preventDefault();
	closeSheet();
	handlers.onOpenGame(link.getAttribute('href').slice(GAME_LINK.length));
}

function onClick(event) {
	const link = event.target.closest(`a[href^="${GAME_LINK}"]`);
	if (link) {
		openLinkedGame(event, link);
		return;
	}
	const control = event.target.closest('[data-act]');
	if (!control || control.matches('select, input')) return;
	const { act, value } = control.dataset;
	if (act === 'retry') handlers.onRetry();
	else if (act === 'open-filters') openSheet({ kind: 'filters' }, control);
	else if (act === 'family-sheet') openSheet({ kind: 'family', id: value }, control);
	else if (act === 'close-sheet') closeSheet();
	else handlers.onChange(CHANGES[act](value, control));
}

function onSelect(event) {
	if (!event.target.matches('select[data-act]')) return;
	handlers.onChange(CHANGES[event.target.dataset.act](event.target.value));
}

function onSearch(event) {
	if (event.target.dataset.act !== 'search') return;
	handlers.onSearch(event.target.value);
	renderResults();
}

function keepFocusInside(event) {
	const controlsInSheet = [...sheetRoot.querySelectorAll('button:not(:disabled), a[href]')];
	const first = controlsInSheet[0];
	const last = controlsInSheet[controlsInSheet.length - 1];
	const inside = sheetRoot.contains(document.activeElement);
	const edge = event.shiftKey ? first : last;
	if (inside && document.activeElement !== edge) return;
	event.preventDefault();
	(event.shiftKey ? last : first).focus();
}

function onKeydown(event) {
	if (!sheet) return;
	if (event.key === 'Escape') closeSheet();
	else if (event.key === 'Tab') keepFocusInside(event);
}

// An image that does not load leaves the initials tile behind it
function onImageError(event) {
	if (event.target.matches('.art img')) event.target.remove();
}

export function initShelfScreen(callbacks) {
	handlers = callbacks;
	for (const root of [page, sheetRoot]) {
		root.addEventListener('click', onClick);
		root.addEventListener('error', onImageError, true);
	}
	page.addEventListener('change', onSelect);
	page.addEventListener('input', onSearch);
	document.addEventListener('keydown', onKeydown);
}
