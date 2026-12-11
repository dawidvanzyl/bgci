import {
	shelfUi,
	setShelfUi,
	setShelfLoad,
	setShelfLoadError,
	setJobsStatus,
	bggSyncEnabled,
	syncRunning,
	setSyncRunning,
	setSyncNotice,
} from './state.js';
import { loadConfig, loadGames, syncBgg, fetchSyncStatus, fetchJobsStatus } from './api.js';
import { isSyncFinished, waitForSyncEnd } from './syncStatus.js';
import { applyBggAvailability } from './bgg.js';
import { fromSaved, toSaved } from './shelfSelections.js';
import { initShelfScreen, renderShelf, closeSheet } from './shelfScreen.js';
import { initGameScreen, renderGame, closeGameSheet } from './gameScreen.js';
import { initFindScreen, renderFind, closeFindSheet } from './findScreen.js';
import { initPulseScreen, renderPulse, pulseBadge } from './pulseScreen.js';
import { renderCharts } from './chartsScreen.js';
import { STATUS_UNREADABLE, SYNC_REQUEST_FAILED } from './pulseModel.js';
import { initShell, renderTabs } from './shell.js';

// ── DOM refs ───────────────────────────────────────────────
const PULSE_TIMES_INTERVAL_MS = 60_000;
const SELECTIONS_KEY = 'bgci-shelf';
const versionBadge = document.getElementById('app-version');

// ── Saved selections ───────────────────────────────────────
function restoreSelections() {
	let text = null;
	try {
		text = localStorage.getItem(SELECTIONS_KEY);
	} catch {
		// Storage can be blocked, and the Shelf then starts with the defaults
	}
	const saved = fromSaved(text);
	setShelfUi({ ...saved, levels: new Set(saved.levels) });
}

function saveSelections() {
	try {
		localStorage.setItem(SELECTIONS_KEY, JSON.stringify(toSaved(shelfUi)));
	} catch {
		// Storage can be blocked, and the selections then last for this visit only
	}
}

// ── Loading ────────────────────────────────────────────────
// The pages and the tab badge draw the same loaded collection
function renderPages() {
	renderShelf();
	renderGame();
	renderFind();
	renderPulse();
	renderCharts();
	renderTabs();
}

async function reloadGames() {
	try {
		await loadGames();
		setShelfLoad('ready');
	} catch (err) {
		setShelfLoad('error');
		setShelfLoadError(err.message);
	}
	renderPages();
}

async function loadJobsStatus() {
	try {
		setJobsStatus(await fetchJobsStatus());
	} catch {
		setJobsStatus(null);
	}
}

// ── Collection sync ────────────────────────────────────────
// The sync goes on while the owner changes pages, so its state lives in the app
async function followSync({ start, failureNotice }) {
	setSyncRunning(true);
	setSyncNotice(null);
	renderPages();
	try {
		await start?.();
		await waitForSyncEnd(fetchSyncStatus);
		await reloadGames();
	} catch {
		setSyncNotice(failureNotice);
	}
	await loadJobsStatus();
	setSyncRunning(false);
	renderPages();
}

function syncNow() {
	if (!syncRunning) followSync({ start: syncBgg, failureNotice: SYNC_REQUEST_FAILED });
}

// A scheduled sync, or one from another window, can already run
async function followRunningSync() {
	try {
		const status = await fetchSyncStatus();
		if (!isSyncFinished(status) && !syncRunning) followSync({ failureNotice: STATUS_UNREADABLE });
	} catch {
		setSyncNotice(STATUS_UNREADABLE);
	}
}

function showVersion(version) {
	if (!version) return;
	versionBadge.textContent = version === 'dev' || version === 'latest' ? version : `v${version}`;
}

async function loadShelf() {
	setShelfLoad('loading');
	setSyncNotice(null);
	renderPages();
	const config = await loadConfig();
	showVersion(config.version);
	applyBggAvailability(config, { onRenderGames: renderPages });
	if (bggSyncEnabled) await followRunningSync();
	await loadJobsStatus();
	await reloadGames();
}

// ── Event binding ──────────────────────────────────────────
function bindShelfEvents() {
	initShelfScreen({
		onChange: (patch) => {
			setShelfUi(patch);
			saveSelections();
			renderShelf();
		},
		onSearch: (q) => setShelfUi({ q }),
		onRetry: loadShelf,
		onImport: syncNow,
	});
}

// ── Bootstrap ──────────────────────────────────────────────
document.addEventListener('DOMContentLoaded', async () => {
	restoreSelections();
	bindShelfEvents();
	initGameScreen({ onRefresh: reloadGames, onRetry: loadShelf });
	initFindScreen({ onRefresh: reloadGames });
	initPulseScreen({ onSyncNow: syncNow, onRetry: loadShelf });
	initShell(
		() => {
			closeSheet();
			closeGameSheet();
			closeFindSheet();
			renderPages();
		},
		{ badge: pulseBadge }
	);
	await loadShelf();
	setInterval(() => {
		renderPulse();
		renderTabs();
	}, PULSE_TIMES_INTERVAL_MS);

	// Signals that the UI is wired. The end-to-end tests wait for it before they interact.
	document.body.dataset.ready = 'true';
});
