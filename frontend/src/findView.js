import {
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
import { art } from './shelfMarkup.js';
import { bannerHtml } from './shelfView.js';

export function headHtml(ctx) {
	const intro = `<h1 class="sr">Find a game</h1><p class="sub top">Search BGG and add in one tap. Not on BGG? Add it by hand below.</p>${bannerHtml(ctx.banner)}`;
	if (ctx.load === 'loading') return `${intro}<div class="skel skel-find" aria-busy="true"></div>`;
	if (ctx.load === 'error') return intro + loadError(ctx.error);
	return intro + searchInput(ctx, 'Search BGG, for example “catan”', 'bigsearch');
}

function factsHtml(row) {
	const facts = [
		row.year,
		row.rating != null && ratingBadgeText(row.rating, null),
		row.weightLevel,
		row.isExpansion && 'expansion',
	];
	return facts
		.filter(Boolean)
		.map((fact) => `<span>${esc(fact)}</span>`)
		.join('');
}

function rowHtml(row) {
	const end = row.owned
		? `<span class="chip sent" data-testid="on-shelf-${esc(row.bggId)}">On your shelf</span>`
		: `<button class="pill sm" ${addAttributes(row)}>${addLabel(row)}</button>`;
	return `<li data-testid="result-${esc(row.bggId)}"><span class="find-cover" aria-hidden="true">${art(row)}</span><span class="grow"><b>${esc(row.name)}</b><span class="meta facts">${factsHtml(row)}</span></span>${end}</li>`;
}

const listHtml = (rows) => `<ul class="rows" data-testid="find-results">${rows.map(rowHtml).join('')}</ul>`;

export function resultsHtml(ctx) {
	if (ctx.load !== 'ready') return '';
	const outcome = showsSearch(ctx) ? searchOutcome(ctx, { searchingClass: 'sub', listHtml }) : '';
	return addErrorCallout(ctx.addError) + outcome;
}

export const manualHtml = () =>
	`<div class="panel find-manual"><h2>Add by hand</h2><p class="sub">Stays in Box Dragon only. No BGG values or history.</p>${manualForm({ actions: `<div class="full">${manualSubmit()}</div>` })}</div>`;
