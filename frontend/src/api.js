import { setAllGames } from './state.js';
import { BGG_REMOVE_NOT_FINISHED, BggAddRefusedError } from './bggRefusal.js';

const API = window.API_OVERRIDE ?? '/api';
export { API };

export async function loadConfig() {
	try {
		const res = await fetch(`${API}/config`);
		return await res.json();
	} catch {
		return { bggConfigured: false, bggReachable: false, bggSearchEnabled: false, bggSyncEnabled: false };
	}
}

export async function loadGames() {
	let res;
	try {
		res = await fetch(`${API}/games`);
	} catch {
		throw new Error('The server did not answer. Check that the app is running, then try again.');
	}
	if (!res.ok) throw new Error(`The server answered with error ${res.status}. Try again in a moment.`);
	try {
		setAllGames(await res.json());
	} catch {
		throw new Error('The server sent an answer the app could not read. Try again in a moment.');
	}
}

export async function saveGame(payload, id) {
	const url = id ? `${API}/games/${id}` : `${API}/games`;
	const method = id ? 'PUT' : 'POST';
	const res = await fetch(url, {
		method,
		headers: { 'Content-Type': 'application/json' },
		body: JSON.stringify(payload),
	});
	if (!res.ok) throw new Error(await res.text());
}

async function addFailure(res, gameName) {
	const text = await res.text();
	try {
		if (res.status === 409 && JSON.parse(text).reason === BGG_REMOVE_NOT_FINISHED) {
			return new BggAddRefusedError(gameName);
		}
	} catch {
		// A body that is not JSON is an ordinary failure, reported with its text
	}
	return new Error(text);
}

export async function saveGameFromBgg(payload) {
	const res = await fetch(`${API}/games/from-bgg`, {
		method: 'POST',
		headers: { 'Content-Type': 'application/json' },
		body: JSON.stringify(payload),
	});
	if (!res.ok) throw await addFailure(res, payload.name);
	return res.json();
}

export async function deleteGame(id) {
	const res = await fetch(`${API}/games/${id}`, { method: 'DELETE' });
	if (!res.ok) throw new Error(await res.text());
}

export async function syncBgg() {
	const res = await fetch(`${API}/sync/bgg`, { method: 'POST' });
	if (!res.ok) throw new Error(await res.text());
}

export async function fetchSyncStatus() {
	const res = await fetch(`${API}/sync/bgg/status`);
	if (res.status === 204) return null;
	if (!res.ok) throw new Error(await res.text());
	return res.json();
}

export async function fetchJobsStatus() {
	const res = await fetch(`${API}/sync/status`);
	if (!res.ok) throw new Error(await res.text());
	return res.json();
}

export async function fetchGameHistory(id) {
	const res = await fetch(`${API}/games/${id}/history`);
	if (!res.ok) throw new Error(await res.text());
	return res.json();
}

export async function searchBgg(q) {
	const res = await fetch(`${API}/bgg/search?query=${encodeURIComponent(q)}`);
	return res.json();
}

export async function fetchBggPreview(bggId) {
	const res = await fetch(`${API}/bgg/game/${bggId}/preview`);
	if (!res.ok) return null;
	return res.json();
}

export async function fetchBggExpansions(bggId) {
	const res = await fetch(`${API}/bgg/game/${bggId}/expansions`);
	if (!res.ok) throw new Error(await res.text());
	return res.json();
}

export async function saveExpansion(payload, parentGameId) {
	const res = await fetch(`${API}/games`, {
		method: 'POST',
		headers: { 'Content-Type': 'application/json' },
		body: JSON.stringify({ ...payload, parentGameId }),
	});
	if (!res.ok) throw new Error(await res.text());
}

export async function saveExpansionFromBgg(bggId, parentGameId) {
	const previewRes = await fetch(`${API}/bgg/game/${bggId}/preview`);
	if (!previewRes.ok) throw new Error('Failed to fetch BGG data for expansion.');
	const preview = await previewRes.json();
	const res = await fetch(`${API}/games/from-bgg`, {
		method: 'POST',
		headers: { 'Content-Type': 'application/json' },
		body: JSON.stringify({ ...preview, parentGameId }),
	});
	if (!res.ok) throw await addFailure(res, preview.name);
	const result = await res.json();
	return { ...result, name: preview.name };
}
