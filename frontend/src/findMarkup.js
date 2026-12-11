import { canSearch, noMatchText } from './findModel.js';
import { errorLine, gameFields } from './gameSheets.js';
import { esc } from './helpers.js';
import { stateBox } from './shelfMarkup.js';

export const MANUAL_FORM_ID = 'manual-form';

export const searchInput = (ctx, placeholder, className = '') =>
	`<input class="${className}" type="search" data-act="search" data-testid="find-search" placeholder="${ctx.searchEnabled ? placeholder : 'BGG search is off'}" aria-label="Search BGG" value="${esc(ctx.query)}" autocomplete="off"${ctx.searchEnabled ? '' : ' disabled'} />`;

export const loadError = (message) => stateBox('state-error', `<h2>Not available</h2><p>${esc(message)}</p>`);

export const addErrorCallout = (message) =>
	message ? `<div class="callout fail" role="alert" data-testid="add-error">${esc(message)}</div>` : '';

export const showsSearch = (ctx) => ctx.searchEnabled && canSearch(ctx.query);

export function searchOutcome(ctx, { searchingClass, listHtml }) {
	if (ctx.searching) return `<p class="${searchingClass}" data-testid="find-loading">Searching BGG…</p>`;
	if (ctx.searchError) {
		return `<div class="callout fail" role="alert" data-testid="find-error">${esc(ctx.searchError)}</div>`;
	}
	if (!ctx.rows) return '';
	if (!ctx.rows.length) {
		return `<div class="callout info" data-testid="find-empty">${esc(noMatchText(ctx.query))}</div>`;
	}
	return listHtml(ctx.rows);
}

export const addAttributes = (row) =>
	`type="button" data-act="add" data-value="${esc(row.bggId)}" data-testid="add-result-${esc(row.bggId)}" aria-label="${addLabel(row)} ${esc(row.name)}"`;

/** An expansion joins its base game on the shelf, so its button says what it adds. */
export const addLabel = (row) => (row.isExpansion ? 'Add Expansion' : 'Add');

export const manualForm = ({ phone = false, actions = '' } = {}) =>
	`<form id="${MANUAL_FORM_ID}" class="f" data-testid="manual-form" novalidate>${gameFields({}, { phone })}${errorLine('manual-error')}${actions}</form>`;

export const manualSubmit = (attributes = '') =>
	`<button type="submit" class="pill primary" data-testid="manual-save"${attributes}>Add to shelf</button>`;
