import { esc } from './helpers.js';
import { stateBox } from './shelfMarkup.js';

export const gameHref = (id) => `#/game/${esc(id)}`;

export const chipHtml = (status, testId) =>
	`<span class="chip ${status.key}" data-testid="${testId}">${status.word}</span>`;

export const byLine = (game) => [game.year && String(game.year), (game.designers ?? []).join(', ')].filter(Boolean);

export function calloutHtml(callout, dashboardUrl) {
	if (!callout) return '';
	if (callout.kind === 'failed') {
		return `<div class="callout fail" data-testid="game-failed">Not added on BGG. The game stays on your shelf and the sync keeps it. <a href="${esc(dashboardUrl)}" data-testid="game-retry">Retry in the jobs dashboard</a>.</div>`;
	}
	const [tone, testId] = callout.kind === 'pending' ? ['pend', 'game-pending'] : ['stale', 'game-stale'];
	return `<div class="callout ${tone}" data-testid="${testId}">${esc(callout.text)}</div>`;
}

export const goneState = () =>
	stateBox(
		'state-missing',
		'<h2>This game is gone</h2><p>It was removed or never existed.</p><a class="pill primary" href="#/shelf" data-testid="missing-shelf">Back to the shelf</a>'
	);

export const loadErrorState = (message) =>
	stateBox(
		'game-load-error',
		`<h2>The shelf did not load</h2><p>${esc(message)}</p><button type="button" class="pill primary" data-act="retry" data-testid="game-retry-load">Try again</button>`
	);

/** What stands above the known expansions: why they cannot be read, and why an add did not happen. */
export function expansionNotices({ searchEnabled, addError }) {
	const off = searchEnabled
		? ''
		: '<p class="callout stale" data-testid="expansions-search-off">BGG search is off, so known expansions cannot be read.</p>';
	const refused = addError
		? `<p class="callout fail" role="alert" data-testid="expansions-error">${esc(addError)}</p>`
		: '';
	return `${off}${refused}`;
}

export function knownState(known) {
	if (known?.status === 'loading') return '<p class="muted">Loading expansions…</p>';
	if (known?.status === 'error') {
		return '<p class="callout fail">Could not read the known expansions from BGG. Try again later.</p>';
	}
	return '';
}

export const addButton = (row, className, label) =>
	`<button type="button" class="${className}" data-act="add" data-value="${esc(row.bggId)}" data-testid="add-expansion-${esc(row.bggId)}">${label}</button>`;
