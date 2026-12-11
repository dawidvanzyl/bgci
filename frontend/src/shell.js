import { TABS, routeOf } from './router.js';

const phoneLayout = window.matchMedia('(max-width: 600px)');
const topTabs = document.getElementById('tabs');
const bottomBar = document.getElementById('mbar');
const shelfPage = document.getElementById('page-shelf');
const findPage = document.getElementById('page-find');
const otherPage = document.getElementById('page-other');
const gamePage = document.getElementById('page-game');

const TAB_ICONS = {
	shelf: '<path d="M3 5h14M3 10h14M3 15h14" />',
	find: '<circle cx="9" cy="9" r="5"/><path d="M13 13l4 4"/>',
	pulse: '<path d="M2 10h4l2-5 4 10 2-5h4"/>',
	charts: '<path d="M3 17V9M8 17V4M13 17v-6M18 17V7"/>',
};

const PLACEHOLDERS = {
	pulse: 'Pulse is not built yet. The sync status is on the Shelf.',
	charts: 'Charts is not built yet.',
};

export const isPhone = () => phoneLayout.matches;

export const currentRoute = () => routeOf(window.location.hash);

function tabHtml({ key, label }, current, className) {
	const active = key === current ? ' aria-current="page"' : '';
	return `<a class="${className}" href="#/${key}" data-testid="nav-${key}"${active}><svg viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true">${TAB_ICONS[key]}</svg>${label}</a>`;
}

export function renderShell() {
	const { tab, gameId } = currentRoute();
	const onGame = gameId !== undefined;
	const phone = isPhone();
	document.body.classList.toggle('m', phone);
	// Only one of the two bars holds the tabs, so each tab is on the page once
	topTabs.innerHTML = phone ? '' : TABS.map((entry) => tabHtml(entry, tab, 'tab')).join('');
	bottomBar.innerHTML = phone ? TABS.map((entry) => tabHtml(entry, tab, 'mtab')).join('') : '';
	shelfPage.hidden = tab !== 'shelf' || onGame;
	gamePage.hidden = !onGame;
	if (!onGame) gamePage.replaceChildren();
	findPage.hidden = tab !== 'find';
	const placeholder = PLACEHOLDERS[tab];
	otherPage.hidden = !placeholder;
	const { heading } = TABS.find((entry) => entry.key === tab);
	otherPage.innerHTML = placeholder
		? `<h1 class="sr">${heading}</h1><p class="placeholder" data-testid="placeholder-${tab}">${placeholder}</p>`
		: '';
}

/** `onChange` runs after a new address and after a change between the phone and the desktop layout. */
export function initShell(onChange) {
	const redraw = () => {
		renderShell();
		onChange();
	};
	window.addEventListener('hashchange', redraw);
	phoneLayout.addEventListener('change', redraw);
	renderShell();
}
