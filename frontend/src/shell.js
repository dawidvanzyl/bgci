import { TABS, routeOf } from './router.js';

const phoneLayout = window.matchMedia('(max-width: 600px)');
const topTabs = document.getElementById('tabs');
const bottomBar = document.getElementById('mbar');
const shelfPage = document.getElementById('page-shelf');
const findPage = document.getElementById('page-find');
const pulsePage = document.getElementById('page-pulse');
const otherPage = document.getElementById('page-other');
const gamePage = document.getElementById('page-game');

const TAB_ICONS = {
	shelf: '<path d="M3 5h14M3 10h14M3 15h14" />',
	find: '<circle cx="9" cy="9" r="5"/><path d="M13 13l4 4"/>',
	pulse: '<path d="M2 10h4l2-5 4 10 2-5h4"/>',
	charts: '<path d="M3 17V9M8 17V4M13 17v-6M18 17V7"/>',
};

const PLACEHOLDERS = {
	charts: 'Charts is not built yet.',
};

const drawnBars = new Map();
let badgeGetter = () => null;

export const isPhone = () => phoneLayout.matches;

export const currentRoute = () => routeOf(window.location.hash);

// The badge is hidden from a screen reader, which reads the count in the name of the link
function tabHtml({ key, label }, current, className, badge) {
	const active = key === current ? ' aria-current="page"' : '';
	const name = badge ? ` aria-label="${label}, ${badge.title}"` : '';
	const count = badge
		? `<span class="badge${badge.tone === 'warn' ? ' warn' : ''}" data-testid="pulse-badge" data-tone="${badge.tone}" title="${badge.title}" aria-hidden="true">${badge.count}</span>`
		: '';
	return `<a class="${className}" href="#/${key}" data-testid="nav-${key}"${active}${name}><svg viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true">${TAB_ICONS[key]}</svg>${label}${count}</a>`;
}

// A bar is drawn again only when it changed, so a data refresh does not take the focus off a tab
function drawBar(bar, html) {
	if (drawnBars.get(bar) === html) return;
	const focused = bar.contains(document.activeElement) ? document.activeElement.dataset.testid : null;
	bar.innerHTML = html;
	drawnBars.set(bar, html);
	if (focused) bar.querySelector(`[data-testid="${focused}"]`)?.focus({ preventScroll: true });
}

export function renderTabs() {
	const { tab } = currentRoute();
	const phone = isPhone();
	const badge = badgeGetter();
	const tabs = (className) =>
		TABS.map((entry) => tabHtml(entry, tab, className, entry.key === 'pulse' ? badge : null)).join('');
	// Only one of the two bars holds the tabs, so each tab is on the page once
	drawBar(topTabs, phone ? '' : tabs('tab'));
	drawBar(bottomBar, phone ? tabs('mtab') : '');
}

export function renderShell() {
	const { tab, gameId } = currentRoute();
	const onGame = gameId !== undefined;
	document.body.classList.toggle('m', isPhone());
	renderTabs();
	shelfPage.hidden = tab !== 'shelf' || onGame;
	gamePage.hidden = !onGame;
	if (!onGame) gamePage.replaceChildren();
	findPage.hidden = tab !== 'find';
	pulsePage.hidden = tab !== 'pulse';
	const placeholder = PLACEHOLDERS[tab];
	otherPage.hidden = !placeholder;
	const { heading } = TABS.find((entry) => entry.key === tab);
	otherPage.innerHTML = placeholder
		? `<h1 class="sr">${heading}</h1><p class="placeholder" data-testid="placeholder-${tab}">${placeholder}</p>`
		: '';
}

/**
 * `onChange` runs after a new address and after a change between the phone and the desktop layout. `badge` gives the
 * badge of the Pulse tab, or null.
 */
export function initShell(onChange, { badge }) {
	badgeGetter = badge;
	const redraw = () => {
		renderShell();
		onChange();
	};
	window.addEventListener('hashchange', redraw);
	phoneLayout.addEventListener('change', redraw);
	renderShell();
}
