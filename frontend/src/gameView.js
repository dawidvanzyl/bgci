import {
	bggTableHtml,
	calloutHtml,
	chipHtml,
	creditsHtml,
	gameHref,
	goneState,
	loadErrorState,
	viewOnBggLink,
	yoursSectionHtml,
} from './gameMarkup.js';
import { creditRows, gameStatus } from './gameModel.js';
import { esc } from './helpers.js';
import { art } from './shelfMarkup.js';

export const loadingHtml = () => '<div class="skel skel-hero" data-testid="game-loading" aria-busy="true"></div>';

export const errorHtml = (message) => loadErrorState(message);

export const goneHtml = () => goneState();

function actionsHtml(game, { canEdit }) {
	const first = canEdit
		? '<button type="button" class="pill" data-act="edit" data-testid="edit-game">Edit</button>'
		: viewOnBggLink(game, 'pill', 'View on BGG');
	return `<div class="hero-actions">
		${first}
		<button type="button" class="pill danger" data-act="remove" data-testid="remove-game">Remove</button>
	</div>`;
}

export function pageHtml({ game, model, dashboardUrl, creditsOpen }) {
	const { parent } = model;
	const parentChip = parent
		? `<a class="chip hand" href="${gameHref(parent.id)}" data-testid="open-parent">Expansion of ${esc(parent.name)}</a>`
		: '';
	const line = model.line ? `<span data-testid="game-line">${esc(model.line)}</span>` : '';
	return `<p class="back"><a href="#/shelf" data-testid="back-shelf">← Shelf</a></p>
	<div class="hero">
		<div class="cover" aria-hidden="true">${art(game, parent)}</div>
		<div class="hero-text">
			${parentChip}
			<h1>${esc(game.name)}</h1>
			<p class="by">${line}${chipHtml(model.status, 'game-status')}</p>
			${creditsHtml(creditRows(game, { limit: 3, open: creditsOpen }))}
			${calloutHtml(model.callout, dashboardUrl)}
			${bggTableHtml(model.bggTable, { phone: false })}
			${yoursSectionHtml(model.yoursTable, { phone: false })}
			<p class="sub" data-testid="game-freshness">${esc(model.freshness)}</p>
			${actionsHtml(game, model)}
		</div>
	</div>
	${model.isBgg ? '<section class="panel history" data-testid="history-section"></section>' : ''}
	${ownedPanel(game, model)}`;
}

function ownedRow(kid) {
	const year = kid.year ? ` <span class="muted">${esc(kid.year)}</span>` : '';
	return `<li data-testid="expansion-${esc(kid.id)}"><span class="grow"><b>${esc(kid.name)}</b>${year}</span>${chipHtml(gameStatus(kid), `expansion-status-${esc(kid.id)}`)}<a class="pill sm" href="${gameHref(kid.id)}" data-testid="open-expansion-${esc(kid.id)}">Open</a></li>`;
}

/** Lists only the expansions on the shelf. Add an expansion from Find. */
function ownedPanel(game, { ownedExpansions }) {
	if (game.parentGameId || !ownedExpansions.length) return '';
	return `<section class="panel known" data-testid="expansions-panel"><h2>Expansions</h2><ul class="rows">${ownedExpansions.map(ownedRow).join('')}</ul></section>`;
}
