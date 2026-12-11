import { FLAG_WORDS } from './coverFlag.js';
import { esc } from './helpers.js';
import { initials, shortName, tileClass, weightTag } from './shelfModel.js';

const lineIcon = (size, box, width, paths) =>
	`<svg width="${size}" height="${size}" viewBox="0 0 ${box} ${box}" fill="none" stroke="currentColor" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${paths}</svg>`;

const PHONE_ICONS = {
	search: '<circle cx="11" cy="11" r="6.5"/><path d="M16 16l4.5 4.5"/>',
	tune: '<path d="M4 7h9M17 7h3M4 17h3M11 17h9"/><circle cx="15" cy="7" r="2.2"/><circle cx="9" cy="17" r="2.2"/>',
	rows: '<path d="M4 6h16M4 12h16M4 18h16"/>',
	grid: '<rect x="4" y="4" width="6.5" height="6.5" rx="1.5"/><rect x="13.5" y="4" width="6.5" height="6.5" rx="1.5"/><rect x="4" y="13.5" width="6.5" height="6.5" rx="1.5"/><rect x="13.5" y="13.5" width="6.5" height="6.5" rx="1.5"/>',
	close: '<path d="M6 6l12 12M18 6L6 18"/>',
	chevron: '<path d="M6 9l6 6 6-6"/>',
	warning: '<path d="M12 4l9 16H3z"/><path d="M12 10v4M12 17v.5"/>',
	back: '<path d="M15 5l-7 7 7 7"/>',
	more: '<circle cx="5" cy="12" r="1.7"/><circle cx="12" cy="12" r="1.7"/><circle cx="19" cy="12" r="1.7"/>',
	plus: '<path d="M12 5v14M5 12h14"/>',
};

export const icon = (name, size = 20) => lineIcon(size, 24, 2, PHONE_ICONS[name]);

export const puzzleIcon = lineIcon(
	13,
	16,
	1.6,
	'<path d="M3 5h3a1.5 1.5 0 1 1 3 0h3v3a1.5 1.5 0 1 1 0 3v3H9a1.5 1.5 0 1 0-3 0H3v-3a1.5 1.5 0 1 0 0-3z"/>'
);

export function art(game, base) {
	const image = game.coverImageUrl ? `<img src="${esc(game.coverImageUrl)}" alt="" loading="lazy" />` : '';
	const tile = tileClass(base ? base.name : game.name);
	return `<span class="art ${tile}">${esc(initials(shortName(game, base)))}${image}</span>`;
}

export function gameLink(game, flag, className = '') {
	const name = flag ? `${game.name}, ${FLAG_WORDS[flag]}` : game.name;
	const classes = className ? ` class="${className}"` : '';
	return `<a${classes} href="#/game/${esc(game.id)}" data-testid="open-game-${esc(game.id)}" aria-label="${esc(name)}">`;
}

export function weightHtml(game, sortKey, tagName, className) {
	const tag = weightTag(game, sortKey);
	if (!tag) return '';
	const figure = tag.figure ? ` ${tag.figure}` : '';
	return `<${tagName} class="${className}" data-testid="weight-${esc(game.id)}" title="${esc(tag.title)}"><b>${tag.label}</b>${figure}</${tagName}>`;
}

export const stateBox = (testId, content) => `<div class="state" data-testid="${testId}">${content}</div>`;

/** A phone bottom sheet. Its close button and its backdrop carry `data-act="close-sheet"`. */
export function bottomSheet(testId, title, body, footer = '') {
	return `<div class="msback" data-act="close-sheet" data-testid="sheet-backdrop"></div>
		<div class="msheet" role="dialog" aria-modal="true" aria-labelledby="sheet-title" data-testid="${testId}">
			<div class="grab" aria-hidden="true"></div>
			<div class="mshh"><h2 id="sheet-title">${esc(title)}</h2><button type="button" class="ibtn flat" data-act="close-sheet" data-testid="sheet-close" aria-label="Close">${icon('close')}</button></div>
			<div class="mshb">${body}</div>
			${footer ? `<div class="mshf">${footer}</div>` : ''}
		</div>`;
}

export const errorState = (message) =>
	stateBox(
		'state-error',
		`<h2>The shelf did not load</h2><p>${esc(message)}</p><button type="button" class="pill primary" data-act="retry" data-testid="retry-load">Try again</button>`
	);

export function emptyState({ syncEnabled, syncRunning, syncNotice }) {
	const orImport = syncEnabled ? ' Or import your BGG collection.' : '';
	const importButton = syncEnabled
		? ` <button type="button" class="pill" data-act="import" data-testid="empty-sync"${syncRunning ? ' disabled' : ''}>${syncRunning ? 'Syncing…' : 'Import from BGG'}</button>`
		: '';
	const notice = syncNotice
		? `<p class="callout fail" role="alert" data-testid="sync-error">${esc(syncNotice)}</p>`
		: '';
	return stateBox(
		'state-empty',
		`<h2>Your shelf is empty</h2><p>Find a game on BGG or add one by hand.${orImport}</p><a class="pill primary" href="#/find" data-testid="empty-find">Find a game</a>${importButton}${notice}`
	);
}

export const noMatchState = (heading) =>
	stateBox(
		'state-no-match',
		`<h2>${heading}</h2><button type="button" class="pill" data-act="clear-all" data-testid="clear-filters">Clear filters</button>`
	);

export const noExpansionsState = () =>
	stateBox(
		'state-no-expansions',
		'<h2>No expansions on your shelf</h2><p>Search BGG on Find to add one. It joins its base game on your shelf.</p>'
	);
