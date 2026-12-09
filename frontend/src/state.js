// ── Mutable state ──────────────────────────────────────────
export let allGames = [];
export let deleteTargetId = null;
export let bggSearchTimer = null;
export let coverPreviewTimer = null;
export let expansionSearchTimer = null;
export let bggReachable = false; // reflects latest /api/config; false until first probe completes
export let bggConfigured = false; // reflects latest /api/config; false until first config load
export let bggSearchEnabled = false; // BGG search is configured and reachable
export let bggPollInterval = null; // polling handle while BGG is unavailable
export let shelfUi = {
	q: '',
	sort: 'name',
	players: null,
	time: null,
	source: 'all',
	levels: new Set(),
	mode: 'base',
	desktopView: 'covers',
	phoneView: 'list',
	open: new Set(), // ids of the base games whose family was opened by hand
};
export let jobsStatus = null; // latest /api/sync/status; null when it could not be read
export let shelfLoad = 'loading'; // loading, ready or error
export let shelfLoadError = '';

// ── State setters ──────────────────────────────────────────
// ES module exports are live bindings but cannot be reassigned from outside.
// These setters allow other modules to update shared mutable state.
export function setAllGames(val) {
	allGames = val;
}
export function setDeleteTargetId(val) {
	deleteTargetId = val;
}
export function setBggSearchTimer(val) {
	bggSearchTimer = val;
}
export function setCoverPreviewTimer(val) {
	coverPreviewTimer = val;
}
export function setExpansionSearchTimer(val) {
	expansionSearchTimer = val;
}
export function setBggReachable(val) {
	bggReachable = val;
}
export function setBggConfigured(val) {
	bggConfigured = val;
}
export function setBggSearchEnabled(val) {
	bggSearchEnabled = val;
}
export function setBggPollInterval(val) {
	bggPollInterval = val;
}
export function setShelfUi(patch) {
	shelfUi = { ...shelfUi, ...patch };
}
export function setJobsStatus(val) {
	jobsStatus = val;
}
export function setShelfLoad(val) {
	shelfLoad = val;
}
export function setShelfLoadError(val) {
	shelfLoadError = val;
}
