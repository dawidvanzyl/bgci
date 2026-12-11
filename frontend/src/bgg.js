import {
	bggReachable,
	bggPollInterval,
	setBggReachable,
	setBggConfigured,
	setBggSearchEnabled,
	setBggPollInterval,
} from './state.js';
import { loadConfig } from './api.js';

// ── BGG Availability ───────────────────────────────────────

// Single entry point for all BGG-related UI state.
// Called on initial load and on each polling check.
// onRenderGames() — callback to redraw the pages when reachability changes
export function applyBggAvailability(config, { onRenderGames } = {}) {
	const wasReachable = bggReachable;
	setBggReachable(config.bggReachable ?? false);
	setBggConfigured(config.bggConfigured ?? false);
	setBggSearchEnabled(config.bggSearchEnabled ?? false);

	// Enable/disable the sync button based on current reachability
	const syncBtn = document.getElementById('btn-sync-bgg');
	if (syncBtn) syncBtn.disabled = !bggReachable;

	// Re-render so the banner reflects current reachability
	if (wasReachable !== bggReachable && onRenderGames) {
		onRenderGames();
	}

	// Start or stop polling
	if (!bggReachable && !bggPollInterval) {
		setBggPollInterval(setInterval(() => checkBggStatus({ onRenderGames }), 2 * 60 * 1000));
	} else if (bggReachable && bggPollInterval) {
		clearInterval(bggPollInterval);
		setBggPollInterval(null);
	}
}

export async function checkBggStatus({ onRenderGames } = {}) {
	const config = await loadConfig();
	applyBggAvailability(config, { onRenderGames });
}
