import {
	MANUAL_FORM_ID,
	addAttributes,
	addErrorCallout,
	addLabel,
	loadError,
	manualForm,
	manualSubmit,
	searchInput,
	searchOutcome,
	showsSearch,
} from './findMarkup.js';
import { esc } from './helpers.js';
import { ratingBadgeText } from './ratingCount.js';
import { art, bottomSheet, icon, puzzleIcon } from './shelfMarkup.js';
import { bannerHtml } from './shelfPhone.js';

export function headHtml(ctx) {
	const header = `<h1 class="sr">Find a game</h1><div class="mtop find"><div class="row"><label class="msearch">${icon('search', 18)}${searchInput(ctx, 'Search BGG')}</label></div></div>${bannerHtml(ctx.banner)}`;
	if (ctx.load === 'loading') return `${header}<span class="mskel mskel-find" aria-busy="true"></span>`;
	if (ctx.load === 'error') return header + loadError(ctx.error);
	return header;
}

function lineHtml(row) {
	const parts = [
		row.isExpansion && `<em class="xt">${puzzleIcon} Expansion</em>`,
		esc(row.year ?? ''),
		row.rating != null && ratingBadgeText(row.rating, null),
		esc(row.weightLevel ?? ''),
	];
	return parts.filter(Boolean).join(' · ');
}

function rowHtml(row) {
	const end = row.owned
		? `<span class="chip sent" data-testid="on-shelf-${esc(row.bggId)}">On shelf</span>`
		: `<button class="mx add" ${addAttributes(row)}>${icon('plus', 14)}${addLabel(row)}</button>`;
	return `<li class="mrow" data-testid="result-${esc(row.bggId)}"><span class="mthw"><span class="mth" aria-hidden="true">${art(row)}</span></span><span class="mtx"><b>${esc(row.name)}</b><span class="ln">${lineHtml(row)}</span></span>${end}</li>`;
}

const listHtml = (rows) => `<ul class="mlist" data-testid="find-results">${rows.map(rowHtml).join('')}</ul>`;

const hintHtml = (searchEnabled) =>
	`<p class="mhint" data-testid="find-hint">${searchEnabled ? 'Type a name to search BGG. Tap Add to put it on your shelf.' : 'BGG search is off. You can still add games by hand.'}</p>`;

export function resultsHtml(ctx) {
	if (ctx.load !== 'ready') return '';
	const outcome = showsSearch(ctx)
		? searchOutcome(ctx, { searchingClass: 'mhint', listHtml })
		: hintHtml(ctx.searchEnabled);
	return addErrorCallout(ctx.addError) + outcome;
}

export const manualHtml = () =>
	`<button type="button" class="mrowbtn" data-act="open-manual" data-testid="open-manual" aria-haspopup="dialog">${icon('plus', 22)}<span><b>Add by hand</b><small>Not on BGG? It stays in Box Dragon only, with no history.</small></span></button>`;

export const manualSheetHtml = () =>
	bottomSheet('manual-sheet', 'Add by hand', manualForm({ phone: true }), manualSubmit(` form="${MANUAL_FORM_ID}"`));
