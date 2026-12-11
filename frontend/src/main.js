import { shelfUi, setShelfUi, setShelfLoad, setShelfLoadError, setJobsStatus } from './state.js';
import { loadConfig, loadGames, syncBgg, fetchSyncStatus, fetchJobsStatus } from './api.js';
import { waitForSyncEnd } from './syncStatus.js';
import {
	initSyncStatus,
	renderSyncStatus,
	renderSyncStatusError,
	showSyncRequestFailure,
	refreshSyncTimes,
} from './syncStatusPanel.js';
import { setButtonLoading, clearButtonLoading } from './helpers.js';
import { applyBggAvailability } from './bgg.js';
import { fromSaved, toSaved } from './shelfSelections.js';
import { initShelfScreen, renderShelf, closeSheet } from './shelfScreen.js';
import { initGameScreen, renderGame, closeGameSheet } from './gameScreen.js';
import { initFindScreen, renderFind, closeFindSheet } from './findScreen.js';
import { initShell } from './shell.js';

// ── DOM refs ───────────────────────────────────────────────
const SYNC_TIMES_INTERVAL_MS = 60_000;
const SELECTIONS_KEY = 'bgci-shelf';
const syncBtn = document.getElementById('btn-sync-bgg');
const versionBadge = document.getElementById('app-version');

let syncEnabled = false;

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
// The Shelf, the game page and Find draw the same loaded collection
function renderPages() {
	renderShelf();
	renderGame();
	renderFind();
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
		const status = await fetchJobsStatus();
		setJobsStatus(status);
		if (syncEnabled) renderSyncStatus(status, new Date());
	} catch {
		setJobsStatus(null);
		if (syncEnabled) renderSyncStatusError();
	}
}

function showVersion(version) {
	if (!version) return;
	versionBadge.textContent = version === 'dev' || version === 'latest' ? version : `v${version}`;
}

function startSyncStatus() {
	syncEnabled = true;
	syncBtn.hidden = false;
	initSyncStatus();
	setInterval(() => refreshSyncTimes(new Date()), SYNC_TIMES_INTERVAL_MS);
}

async function loadShelf() {
	setShelfLoad('loading');
	renderPages();
	const config = await loadConfig();
	showVersion(config.version);
	applyBggAvailability(config, { onRenderGames: renderPages });
	if (config.bggSyncEnabled && !syncEnabled) startSyncStatus();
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
	});
}

function bindEvents() {
	// Sync BGG button
	syncBtn.addEventListener('click', async () => {
		setButtonLoading(syncBtn, 'Syncing…');
		let requestFailed = false;
		try {
			await syncBgg();
			await waitForSyncEnd(fetchSyncStatus);
			await reloadGames();
		} catch {
			requestFailed = true;
		}
		await loadJobsStatus();
		renderShelf();
		if (requestFailed) showSyncRequestFailure(new Date());
		clearButtonLoading(syncBtn);
	});
}

// ── Bootstrap ──────────────────────────────────────────────
document.addEventListener('DOMContentLoaded', async () => {
	restoreSelections();
	bindShelfEvents();
	initGameScreen({ onRefresh: reloadGames, onRetry: loadShelf });
	initFindScreen({ onRefresh: reloadGames });
	initShell(() => {
		closeSheet();
		closeGameSheet();
		closeFindSheet();
		renderPages();
	});
	bindEvents();
	await loadShelf();

	// Signals that the UI is wired. The end-to-end tests wait for it before they interact.
	document.body.dataset.ready = 'true';
});
