import {
	addButton,
	byLine,
	calloutHtml,
	chipHtml,
	expansionNotices,
	gameHref,
	goneState,
	knownState,
	loadErrorState,
} from './gameMarkup.js';
import { READ_ONLY_REASON, gameStatus } from './gameModel.js';
import { esc } from './helpers.js';
import { art } from './shelfMarkup.js';

export const loadingHtml = () => '<div class="skel skel-hero" data-testid="game-loading" aria-busy="true"></div>';

export const errorHtml = (message) => loadErrorState(message);

export const goneHtml = () => goneState();

function factHtml({ key, label, value, sub, title }) {
	const hint = title ? ` title="${esc(title)}"` : '';
	const under = sub ? `<span>${esc(sub)}</span>` : '';
	return `<div class="fact" data-testid="fact-${key}"${hint}><span>${label}</span><b>${esc(value)}</b>${under}</div>`;
}

function actionsHtml({ canEdit }) {
	const locked = canEdit ? '' : ` disabled title="${READ_ONLY_REASON}"`;
	const note = canEdit ? '' : '<span class="muted">BGG values are read-only</span>';
	return `<div class="hero-actions">
		<button type="button" class="pill" data-act="edit" data-testid="edit-game"${locked}>Edit</button>
		<button type="button" class="pill danger" data-act="remove" data-testid="remove-game">Remove</button>${note}
	</div>`;
}

export function pageHtml({ game, model, dashboardUrl }) {
	const { parent } = model;
	const parentChip = parent
		? `<a class="chip hand" href="${gameHref(parent.id)}" data-testid="open-parent">Expansion of ${esc(parent.name)}</a>`
		: '';
	const by = byLine(game)
		.map((part) => `<span>${esc(part)}</span>`)
		.join('');
	return `<p class="back"><a href="#/shelf" data-testid="back-shelf">← Shelf</a></p>
	<div class="hero">
		<div class="cover" aria-hidden="true">${art(game, parent)}</div>
		<div class="hero-text">
			${parentChip}
			<h1>${esc(game.name)}</h1>
			<p class="by">${by}<span>${chipHtml(model.status, 'game-status')}</span></p>
			${calloutHtml(model.callout, dashboardUrl)}
			<div class="facts">${model.facts.map(factHtml).join('')}</div>
			<p class="sub" data-testid="game-freshness">${esc(model.freshness)}</p>
			${actionsHtml(model)}
		</div>
	</div>
	${model.isBgg ? '<section class="panel history" data-testid="history-section"></section>' : ''}
	<div data-slot="expansions"></div>`;
}

function rowHtml(row, searchEnabled) {
	const year = row.year ? ` <span class="muted">${esc(row.year)}</span>` : '';
	let end = searchEnabled ? addButton(row, 'pill primary sm', 'Add') : '';
	if (row.owned) {
		end = `${chipHtml(gameStatus(row.owned), `expansion-status-${esc(row.bggId)}`)}<a class="pill sm" href="${gameHref(row.owned.id)}" data-testid="open-expansion-${esc(row.bggId)}">Open</a>`;
	}
	return `<li data-testid="expansion-${esc(row.bggId)}"><span class="grow"><b>${esc(row.name)}</b>${year}</span>${end}</li>`;
}

function knownList({ known, rows, searchEnabled }) {
	if (known?.status !== 'ready') return knownState(known);
	if (!rows.length) return '<p class="muted">BGG lists no expansions.</p>';
	return `<ul class="rows">${rows.map((row) => rowHtml(row, searchEnabled)).join('')}</ul>`;
}

export function expansionsHtml(ctx) {
	if (!ctx.model.isBgg || ctx.game.parentGameId) return '';
	return `<section class="panel known" data-testid="expansions-panel"><h2>Expansions</h2>${expansionNotices(ctx)}${knownList(ctx)}</section>`;
}
