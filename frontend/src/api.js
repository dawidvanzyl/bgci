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

export async function addGame(payload) {
	const res = await fetch(`${API}/games`, {
		method: 'POST',
		headers: { 'Content-Type': 'application/json' },
		body: JSON.stringify(payload),
	});
	if (!res.ok) throw new Error(await res.text());
	return res.json();
}

export async function saveGame(payload, id) {
	const res = await fetch(`${API}/games/${id}`, {
		method: 'PUT',
		headers: { 'Content-Type': 'application/json' },
		body: JSON.stringify(payload),
	});
	if (!res.ok) throw new Error(await res.text());
}

const VALUE_BODY_FIELDS = { rating: 'rating', weight: 'weightVote', age: 'ageVote' };

/** Saves my rating, my weight vote or my age vote, or clears it when the payload says so. */
export async function saveOwnerValue(id, key, payload) {
	const url = `${API}/games/${id}/owner-values/${key}`;
	const res = payload.clear
		? await fetch(url, { method: 'DELETE' })
		: await fetch(url, {
				method: 'PUT',
				headers: { 'Content-Type': 'application/json' },
				body: JSON.stringify({ [VALUE_BODY_FIELDS[key]]: payload[VALUE_BODY_FIELDS[key]] }),
			});
	if (!res.ok) throw new Error(await res.text());
}

const sendUrl = (id, value, action) => `${API}/games/${id}/owner-values/${value}/${action}`;

export async function retrySend(id, value) {
	const res = await fetch(sendUrl(id, value, 'retry'), { method: 'POST' });
	if (!res.ok) throw new Error(await res.text());
}

export async function cancelSend(id, value) {
	const res = await fetch(sendUrl(id, value, 'cancel'), { method: 'POST' });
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
	const noAnswer = 'The BGG search did not answer. Try again in a moment.';
	let res;
	try {
		res = await fetch(`${API}/bgg/search?query=${encodeURIComponent(q)}`);
	} catch {
		throw new Error(noAnswer);
	}
	// Only the 503 body is a sentence for the owner; other failure bodies can hold exception text
	if (!res.ok) throw new Error(res.status === 503 ? await res.text() : noAnswer);
	try {
		return await res.json();
	} catch {
		throw new Error(noAnswer);
	}
}

/** The preview links an expansion to its base game when that base game is on the shelf. */
export async function addFromBgg(bggId) {
	const previewRes = await fetch(`${API}/bgg/game/${bggId}/preview`);
	if (!previewRes.ok) throw new Error('Failed to fetch BGG data.');
	const preview = await previewRes.json();
	const result = await saveGameFromBgg(preview);
	return { ...result, name: preview.name };
}
