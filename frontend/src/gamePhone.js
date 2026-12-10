import { FLAG_WORDS, isProblem } from './coverFlag.js';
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
import { esc } from './helpers.js';
import { art, icon, puzzleIcon } from './shelfMarkup.js';
import { plural, shortName, shortRating, weightTag } from './shelfModel.js';

function backBar(game) {
	const end = game
		? `<button type="button" class="ibtn flat" data-act="actions" data-testid="game-actions" aria-haspopup="dialog" aria-label="Edit or remove">${icon('more', 22)}</button>`
		: '<span class="mhead-end"></span>';
	return `<div class="mhead"><a class="mback" href="#/shelf" data-testid="back-shelf">${icon('back', 22)}Shelf</a><span class="t">${game ? esc(game.name) : ''}</span>${end}</div>`;
}

export const loadingHtml = () =>
	`${backBar(null)}<div data-testid="game-loading" aria-busy="true">
		<div class="mhero"><span class="mskel mskel-hero"></span><span class="mhx mskel-text"><span class="mskel mskel-title"></span><span class="mskel mskel-line"></span></span></div>
		<span class="mskel mskel-stats"></span>
	</div>`;

export const errorHtml = (message) => `${backBar(null)}${loadErrorState(message)}`;

export const goneHtml = () => `${backBar(null)}${goneState()}`;

function relationHtml({ parent, expansionCount }) {
	if (parent) {
		return `<a class="mpar" href="${gameHref(parent.id)}" data-testid="open-parent">${puzzleIcon}Expansion of ${esc(parent.name)} ›</a>`;
	}
	if (!expansionCount) return '';
	return `<span class="mpar base" data-testid="base-line">Base game · ${plural(expansionCount, 'expansion')}</span>`;
}

function statsHtml(facts) {
	if (!facts.length) return '';
	const tiles = facts.map(({ key, phoneLabel, value, phoneSub, title }) => {
		const hint = title ? ` title="${esc(title)}"` : '';
		const under = phoneSub ? `<span>${esc(phoneSub)}</span>` : '';
		return `<div data-testid="fact-${key}"${hint}><small>${phoneLabel}</small><b>${esc(value)}</b>${under}</div>`;
	});
	return `<div class="mstats n-${tiles.length}">${tiles.join('')}</div>`;
}

function ownedRow(kid, base, flag) {
	const dot = isProblem(flag)
		? `<i class="mdot d-${flag}" role="img" aria-label="${FLAG_WORDS[flag]}" title="${FLAG_WORDS[flag]}" data-testid="owned-dot-${esc(kid.id)}"></i>`
		: '';
	const level = weightTag(kid);
	const line = [
		isProblem(flag) ? `<em class="t-${flag}">${FLAG_WORDS[flag]}</em>` : '',
		level ? `<em class="lv" title="${esc(level.title)}"><b>${level.label}</b></em>` : '',
		shortRating(kid),
	]
		.filter(Boolean)
		.join(' · ');
	return `<li class="mrow" data-testid="owned-${esc(kid.id)}">
		<a href="${gameHref(kid.id)}" data-testid="open-owned-${esc(kid.id)}">
			<span class="mthw sm"><span class="mth" aria-hidden="true">${art(kid, base)}</span>${dot}</span>
			<span class="mtx"><b>${esc(shortName(kid, base))}</b><span class="ln">${line}</span></span>
		</a>
	</li>`;
}

function ownedHtml(game, { ownedExpansions }, flagOf) {
	if (!ownedExpansions.length) return '';
	const rows = ownedExpansions.map((kid) => ownedRow(kid, game, flagOf(kid))).join('');
	return `<section class="msec" data-testid="owned-expansions"><h2>On your shelf · ${ownedExpansions.length}</h2><ul class="mlist">${rows}</ul></section>`;
}

export function pageHtml({ game, model, dashboardUrl, flagOf }) {
	return `${backBar(game)}
	<div class="mhero">
		<span class="cv" aria-hidden="true">${art(game, model.parent)}</span>
		<div class="mhx">
			${relationHtml(model)}
			<h1>${esc(game.name)}</h1>
			<p class="mby">${byLine(game).map(esc).join(' · ')}</p>
			${chipHtml(model.status, 'game-status')}
		</div>
	</div>
	${calloutHtml(model.callout, dashboardUrl)}
	${statsHtml(model.facts)}
	<p class="mfr" data-testid="game-freshness">${esc(model.freshness)}</p>
	${model.isBgg ? '<section class="msec" data-testid="history-section"></section>' : ''}
	${ownedHtml(game, model, flagOf)}
	<div data-slot="expansions"></div>`;
}

function knownRow(row, searchEnabled) {
	const button = searchEnabled ? addButton(row, 'mx add', `${icon('plus', 14)}Add`) : '';
	return `<li class="mrow" data-testid="expansion-${esc(row.bggId)}"><span class="mtx"><b>${esc(row.name)}</b><span class="ln">${esc(row.year ?? '')}</span></span>${button}</li>`;
}

export function expansionsHtml(ctx) {
	const { game, model, known, rows, searchEnabled } = ctx;
	if (!model.isBgg || game.parentGameId) return '';
	const notOwned = rows.filter((row) => !row.owned);
	const list = notOwned.length
		? `<ul class="mlist">${notOwned.map((row) => knownRow(row, searchEnabled)).join('')}</ul>`
		: '';
	const content = `${expansionNotices(ctx)}${knownState(known)}${list}`;
	if (!content) return '';
	return `<section class="msec" data-testid="more-expansions"><h2>More expansions on BGG</h2>${content}</section>`;
}
