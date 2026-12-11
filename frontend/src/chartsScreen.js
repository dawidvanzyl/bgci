import { fetchGameHistory } from './api.js';
import { gamesForChanges, latestChanges, weightSpread } from './chartsModel.js';
import * as phone from './chartsPhone.js';
import * as desktop from './chartsView.js';
import { freshnessLine, shelfBanner, updatedLine } from './freshness.js';
import { esc } from './helpers.js';
import { stateBox } from './shelfMarkup.js';
import { currentRoute, isPhone } from './shell.js';
import { allGames, bggConfigured, bggReachable, jobsStatus, shelfLoad, shelfLoadError } from './state.js';

const page = document.getElementById('page-charts');
const head = page.querySelector('[data-slot="charts-head"]');
const body = page.querySelector('[data-slot="charts-body"]');

// The latest changes of one set of games: `{ key, status, rows }`
let changes = null;

const errorHtml = (message) => stateBox('state-error', `<h2>No charts</h2><p>${esc(message)}</p>`);

const emptyHtml = () =>
	stateBox(
		'charts-empty',
		'<h2>No BGG games yet</h2><p>Charts need games from BGG. Games added by hand have no history.</p><a class="pill primary" href="#/find" data-testid="charts-find">Find a game</a>'
	);

function context(now) {
	const config = { bggConfigured, bggReachable };
	const ready = shelfLoad === 'ready';
	return {
		banner: ready ? shelfBanner(config, jobsStatus, now) : null,
		freshness: ready ? freshnessLine(config, jobsStatus?.refresh, now) : '',
		updated: ready ? updatedLine(config, jobsStatus?.refresh, now) : '',
		spread: weightSpread(allGames),
		changes,
	};
}

async function loadChanges(asked, games) {
	let answer;
	try {
		const entries = await Promise.all(
			games.map(async (game) => ({ game, snapshots: await fetchGameHistory(game.id) }))
		);
		answer = { status: 'ready', rows: latestChanges(entries) };
	} catch {
		answer = { status: 'error', rows: [] };
	}
	if (changes !== asked) return;
	changes = { key: asked.key, ...answer };
	renderCharts();
}

/** Starts a load when the games to read are not the ones already asked for. Returns the start, to run after a draw. */
function askForChanges() {
	const games = gamesForChanges(allGames);
	const key = JSON.stringify(games.map((game) => [game.id, game.lastChangedAt]));
	if (changes?.key === key) return null;
	const asked = { key, status: 'loading', rows: [] };
	changes = asked;
	return () => loadChanges(asked, games);
}

function keepingFocus(draw) {
	const focused = document.activeElement;
	const testId = page.contains(focused) ? focused.dataset.testid : null;
	draw();
	if (testId) page.querySelector(`[data-testid="${CSS.escape(testId)}"]`)?.focus({ preventScroll: true });
}

export function renderCharts() {
	if (currentRoute().tab !== 'charts') {
		head.replaceChildren();
		body.replaceChildren();
		// A failed load is asked again on the next visit
		if (changes?.status === 'error') changes = null;
		return;
	}
	const layout = isPhone() ? phone : desktop;
	const hasPanels = shelfLoad === 'ready' && allGames.some((game) => game.bggId);
	const startLoad = hasPanels ? askForChanges() : null;
	const ctx = context(new Date());
	keepingFocus(() => {
		head.innerHTML = layout.headHtml(ctx);
		if (shelfLoad === 'loading') body.innerHTML = layout.skeletonHtml();
		else if (shelfLoad === 'error') body.innerHTML = errorHtml(shelfLoadError);
		else if (!hasPanels) body.innerHTML = emptyHtml();
		else body.innerHTML = layout.bodyHtml(ctx);
	});
	startLoad?.();
}
