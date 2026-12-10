import {
	allGames,
	bggReachable,
	bggConfigured,
	setBggSearchTimer,
	bggSearchTimer,
	coverPreviewTimer,
	setCoverPreviewTimer,
	setDeleteTargetId,
	shelfUi,
	setShelfUi,
	setShelfLoad,
	setShelfLoadError,
	setJobsStatus,
} from './state.js';
import { loadConfig, loadGames, syncBgg, fetchSyncStatus, fetchJobsStatus, searchBgg } from './api.js';
import { waitForSyncEnd } from './syncStatus.js';
import {
	initSyncStatus,
	renderSyncStatus,
	renderSyncStatusError,
	showSyncRequestFailure,
	refreshSyncTimes,
} from './syncStatusPanel.js';
import { setButtonLoading, clearButtonLoading } from './helpers.js';
import { applyBggAvailability, hideBggResults, showBggLoading, renderBggResults, selectBggGame } from './bgg.js';
import { initTooltips } from './tooltip.js';
import { initWeightScale } from './weightScale.js';
import { openModal, closeModal, handleFormSubmit, updateCoverPreview, handleConfirmDelete } from './modal.js';
import { fromSaved, toSaved } from './shelfSelections.js';
import { initShelfScreen, renderShelf, closeSheet } from './shelfScreen.js';
import { initShell } from './shell.js';

// ── DOM refs ───────────────────────────────────────────────
const SYNC_TIMES_INTERVAL_MS = 60_000;
const SELECTIONS_KEY = 'bgci-shelf';
const bggSearchInput = document.getElementById('bgg-search-input');
const bggResults = document.getElementById('bgg-search-results');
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
async function reloadGames() {
	try {
		await loadGames();
		setShelfLoad('ready');
	} catch (err) {
		setShelfLoad('error');
		setShelfLoadError(err.message);
	}
	renderShelf();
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
	renderShelf();
	const config = await loadConfig();
	showVersion(config.version);
	applyBggAvailability(config, { onRenderGames: renderShelf });
	if (config.bggSyncEnabled && !syncEnabled) startSyncStatus();
	await loadJobsStatus();
	await reloadGames();
}

const openGame = (id, readOnly = true, preview = null) => openModal(id, readOnly, preview, { onRefresh: reloadGames });

// ── Event binding ──────────────────────────────────────────
function bindShelfEvents() {
	initShelfScreen({
		onChange: (patch) => {
			setShelfUi(patch);
			saveSelections();
			renderShelf();
		},
		onSearch: (q) => setShelfUi({ q }),
		onOpenGame: (id) => openGame(id),
		onRetry: loadShelf,
	});
}

function bindEvents() {
	initTooltips();
	initWeightScale();
	document.getElementById('btn-add-manual').addEventListener('click', () => openModal());
	document.getElementById('modal-close').addEventListener('click', closeModal);
	document.getElementById('btn-cancel').addEventListener('click', closeModal);

	document.getElementById('game-form').addEventListener('submit', (e) => handleFormSubmit(e, { onSaved: reloadGames }));

	// BGG search input — always bound; the input itself is disabled when unavailable/unconfigured
	bggSearchInput.addEventListener('input', () => {
		if (!bggReachable || !bggConfigured) return;
		clearTimeout(bggSearchTimer);
		const q = bggSearchInput.value.trim();
		if (q.length < 2) {
			hideBggResults();
			return;
		}
		setBggSearchTimer(
			setTimeout(async () => {
				showBggLoading();
				try {
					const data = await searchBgg(q);
					const allGameBggIds = new Set(allGames.filter((g) => g.bggId).map((g) => g.bggId));
					const filtered = data.filter((r) => !allGameBggIds.has(r.bggId));
					renderBggResults(filtered, {
						onSelect: (result) => selectBggGame(result, { onOpenModal: openGame }),
					});
				} catch {
					hideBggResults();
				}
			}, 400)
		);
	});

	document.addEventListener('click', (e) => {
		if (!bggResults.contains(e.target) && e.target !== bggSearchInput) hideBggResults();
	});

	document.getElementById('form-cover').addEventListener('input', (e) => {
		clearTimeout(coverPreviewTimer);
		const url = e.target.value.trim();
		setCoverPreviewTimer(setTimeout(() => updateCoverPreview(url), 400));
	});

	document.getElementById('btn-confirm-cancel').addEventListener('click', () => {
		document.getElementById('confirm-overlay').classList.add('hidden');
		setDeleteTargetId(null);
	});

	document
		.getElementById('btn-confirm-delete')
		.addEventListener('click', () => handleConfirmDelete({ onDeleted: reloadGames }));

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
	initShell(() => {
		closeSheet();
		renderShelf();
	});
	bindEvents();
	await loadShelf();

	// Signals that the UI is wired. The end-to-end tests wait for it before they interact.
	document.body.dataset.ready = 'true';
});
