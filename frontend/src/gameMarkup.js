import { esc } from './helpers.js';
import { stateBox } from './shelfMarkup.js';

export const gameHref = (id) => `#/game/${esc(id)}`;

/** A BGG game cannot be edited, so its page links to the game on BoardGameGeek in place of Edit. */
export const viewOnBggLink = (game, className, content) =>
	`<a class="${className}" href="https://boardgamegeek.com/boardgame/${Number(game.bggId)}" target="_blank" rel="noopener" data-testid="view-on-bgg">${content}</a>`;

export const chipHtml = (status, testId) =>
	`<span class="chip ${status.key}" data-testid="${testId}">${status.word}</span>`;

function creditToggle({ key, more, expanded }) {
	if (!more) return '';
	const text = expanded ? 'Show less' : `+${more} more`;
	return `<button type="button" class="more" data-act="credits" data-value="${key}" data-testid="credit-more-${key}" aria-expanded="${expanded}">${text}</button>`;
}

/** The designers, artists and publishers of a game. A game without credits has no block at all. */
export function creditsHtml(rows, className = 'credits') {
	if (!rows.length) return '';
	const items = rows
		.map(
			(row) =>
				`<div data-testid="credit-${row.key}"><dt>${row.label}</dt><dd><span data-testid="credit-names-${row.key}">${esc(row.shown.join(', '))}</span>${creditToggle(row)}</dd></div>`
		)
		.join('');
	return `<dl class="${className}" data-testid="credits">${items}</dl>`;
}

export function calloutHtml(callout, dashboardUrl) {
	if (!callout) return '';
	if (callout.kind === 'failed') {
		return `<div class="callout fail" data-testid="game-failed">Not added on BGG. The game stays on your shelf and the sync keeps it. <a href="${esc(dashboardUrl)}" data-testid="game-retry">Retry in the jobs dashboard</a>.</div>`;
	}
	const [tone, testId] = callout.kind === 'pending' ? ['pend', 'game-pending'] : ['stale', 'game-stale'];
	return `<div class="callout ${tone}" data-testid="${testId}">${esc(callout.text)}</div>`;
}

function bggCellHtml({ key, value, note, phoneNote, title, noVotes }, phone) {
	const shown = phone ? phoneNote : note;
	const hint = title ? ` title="${esc(title)}"` : '';
	const klass = noVotes ? ' class="no"' : '';
	const under = shown ? `<small data-testid="bgg-${key}-note">${esc(shown)}</small>` : '';
	return `<td data-testid="bgg-${key}"${hint}${klass}>${esc(value)}${under}</td>`;
}

const headingsHtml = (cells, rowClass = '') =>
	`<tr${rowClass}>${cells.map(({ label }) => `<th scope="col">${esc(label)}</th>`).join('')}</tr>`;

const valuesHtml = (cells, phone, renderCell) => `<tr>${cells.map((cell) => renderCell(cell, phone)).join('')}</tr>`;

function tableRowsHtml(cells, phone, renderCell) {
	if (!phone) return `<thead>${headingsHtml(cells)}</thead><tbody>${valuesHtml(cells, false, renderCell)}</tbody>`;
	const rows = [];
	for (let at = 0; at < cells.length; at += 2) {
		const pair = cells.slice(at, at + 2);
		rows.push(headingsHtml(pair, at ? ' class="h2"' : ''), valuesHtml(pair, true, renderCell));
	}
	return rows.join('');
}

/** The BGG values of a game: one row on a wide page, rows of two on a phone. */
export function bggTableHtml(table, { phone }) {
	if (!table) return '';
	return `<section class="ht" aria-labelledby="bgg-table-title" data-testid="bgg-table"><h2 id="bgg-table-title">BGG</h2><table>${tableRowsHtml(table.cells, phone, bggCellHtml)}</table></section>`;
}

const yoursCellHtml = ({ key, value }) => `<td data-testid="yours-${key}">${esc(value)}</td>`;

/** My values of a game: the layout of the BGG table, or one line when I have none. */
export function yoursSectionHtml(table, { phone }) {
	if (!table) return '';
	const body = table.emptyText
		? `<div class="hz" data-testid="yours-empty"><span>${esc(table.emptyText)}</span></div>`
		: `<table data-testid="yours-table">${tableRowsHtml(table.cells, phone, yoursCellHtml)}</table>`;
	return `<section class="ht" aria-labelledby="yours-table-title" data-testid="yours-section"><h2 id="yours-table-title">Yours</h2>${body}</section>`;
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
