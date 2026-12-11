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
