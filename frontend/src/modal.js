import {
	setButtonLoading,
	clearButtonLoading,
	showInlineError,
	showInlineWarning,
	intOrNull,
	floatOrNull,
} from './helpers.js';
import { BggAddRefusedError, refusedAddMessage } from './bggRefusal.js';
import { saveGame, saveGameFromBgg } from './api.js';

// ── DOM refs ───────────────────────────────────────────────
const modalOverlay = document.getElementById('modal-overlay');
const modalTitle = document.getElementById('modal-title');
const gameForm = document.getElementById('game-form');
const formActions = gameForm.querySelector('.form-actions');

// ── Cover Image Preview ────────────────────────────────────
export function updateCoverPreview(url) {
	const container = document.getElementById('cover-preview');
	if (!url) {
		container.textContent = '';
		container.innerHTML = '&#127921;';
		container.className = 'cover-preview-box cover-preview-empty';
		return;
	}
	const img = document.createElement('img');
	img.src = url;
	img.alt = 'Cover preview';
	img.className = 'cover-preview-box';
	img.onerror = () => {
		container.innerHTML = '&#127921;';
		container.className = 'cover-preview-box cover-preview-empty';
	};
	container.className = '';
	container.innerHTML = '';
	container.appendChild(img);
}

// ── Modal ──────────────────────────────────────────────────
export function openModal(bggPreview = null) {
	gameForm.reset();
	document.getElementById('form-bgg-id').value = '';
	document.getElementById('form-bgg-rating-count').value = '';
	document.getElementById('form-bgg-rank').value = '';
	updateCoverPreview('');

	if (bggPreview) {
		modalTitle.textContent = 'Add from BGG';
		document.getElementById('form-bgg-id').value = bggPreview.bggId ?? '';
		document.getElementById('form-bgg-rating-count').value = bggPreview.bggRatingCount ?? '';
		document.getElementById('form-bgg-rank').value = bggPreview.bggRank ?? '';
		document.getElementById('form-name').value = bggPreview.name ?? '';
		document.getElementById('form-year').value = bggPreview.year ?? '';
		document.getElementById('form-bgg-rating').value = bggPreview.bggRating ?? '';
		document.getElementById('form-bgg-weight').value = bggPreview.bggWeight ?? '';
		document.getElementById('form-min-age').value = bggPreview.minAge ?? '';
		document.getElementById('form-min-players').value = bggPreview.minPlayers ?? '';
		document.getElementById('form-max-players').value = bggPreview.maxPlayers ?? '';
		document.getElementById('form-best-player-count-min').value = bggPreview.bestPlayerCountMin ?? '';
		document.getElementById('form-best-player-count-max').value = bggPreview.bestPlayerCountMax ?? '';
		document.getElementById('form-play-time').value = bggPreview.playTimeMinutes ?? '';
		document.getElementById('form-min-play-time').value = bggPreview.minPlayTimeMinutes ?? '';
		document.getElementById('form-max-play-time').value = bggPreview.maxPlayTimeMinutes ?? '';
		document.getElementById('form-cover').value = bggPreview.coverImageUrl ?? '';
		updateCoverPreview(bggPreview.coverImageUrl ?? '');
		document.getElementById('form-categories').value = (bggPreview.categories || []).join(', ');
		document.getElementById('form-mechanics').value = (bggPreview.mechanics || []).join(', ');
		document.getElementById('form-designers').value = (bggPreview.designers || []).join(', ');
		document.getElementById('form-artists').value = (bggPreview.artists || []).join(', ');
		document.getElementById('form-publishers').value = (bggPreview.publishers || []).join(', ');
		document.getElementById('form-subdomains').value = (bggPreview.subdomains || []).join(', ');
		document.getElementById('form-description').value = bggPreview.description ?? '';
	} else {
		modalTitle.textContent = 'Add Game Manually';
	}

	modalOverlay.classList.remove('hidden');
	document.getElementById('form-name').focus();
}

export function closeModal() {
	modalOverlay.classList.add('hidden');
}

export async function handleFormSubmit(e, { onSaved } = {}) {
	e.preventDefault();

	const name = document.getElementById('form-name').value.trim();
	if (!name) {
		document.getElementById('form-name').focus();
		return;
	}

	const bggId = parseInt(document.getElementById('form-bgg-id').value) || null;

	const splitTags = (val) =>
		val
			.split(',')
			.map((s) => s.trim())
			.filter(Boolean);

	const payload = {
		name,
		year: intOrNull('form-year'),
		description: document.getElementById('form-description').value.trim() || null,
		minPlayers: intOrNull('form-min-players'),
		maxPlayers: intOrNull('form-max-players'),
		playTimeMinutes: intOrNull('form-play-time'),
		minPlayTimeMinutes: intOrNull('form-min-play-time'),
		maxPlayTimeMinutes: intOrNull('form-max-play-time'),
		bggRating: floatOrNull('form-bgg-rating'),
		bggWeight: floatOrNull('form-bgg-weight'),
		minAge: intOrNull('form-min-age'),
		coverImageUrl: document.getElementById('form-cover').value.trim() || null,
		categories: splitTags(document.getElementById('form-categories').value),
		mechanics: splitTags(document.getElementById('form-mechanics').value),
		designers: splitTags(document.getElementById('form-designers').value),
		artists: splitTags(document.getElementById('form-artists').value),
		publishers: splitTags(document.getElementById('form-publishers').value),
		subdomains: splitTags(document.getElementById('form-subdomains').value),
		bestPlayerCountMin: intOrNull('form-best-player-count-min'),
		bestPlayerCountMax: intOrNull('form-best-player-count-max'),
	};

	const saveBtn = document.getElementById('btn-save');
	setButtonLoading(saveBtn, 'Saving\u2026');

	try {
		if (bggId) {
			await saveGameFromBgg({
				...payload,
				bggId,
				bggRatingCount: intOrNull('form-bgg-rating-count'),
				bggRank: intOrNull('form-bgg-rank'),
			});
		} else {
			await saveGame(payload, null);
		}
		closeModal();
		if (onSaved) await onSaved();
	} catch (err) {
		if (err instanceof BggAddRefusedError) {
			showInlineWarning(formActions, refusedAddMessage(err.gameName, { expansion: false }), { spaced: true });
		} else {
			showInlineError(saveBtn, err.message);
		}
	} finally {
		clearButtonLoading(saveBtn);
	}
}
