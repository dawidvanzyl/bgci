import { shelfBanner } from './freshness.js';
import { esc } from './helpers.js';
import { badgeOf, jobCards, needsAttention } from './pulseModel.js';
import * as phone from './pulsePhone.js';
import * as desktop from './pulseView.js';
import { DASHBOARD_URL } from './runtimeConfig.js';
import { stateBox } from './shelfMarkup.js';
import { currentRoute, isPhone } from './shell.js';
import {
	allGames,
	bggConfigured,
	bggReachable,
	bggSyncEnabled,
	jobsStatus,
	shelfLoad,
	shelfLoadError,
	syncNotice,
	syncRunning,
} from './state.js';

const NO_STATUS = 'Could not load the sync status. Check that the app is running, then try again.';

const page = document.getElementById('page-pulse');
const head = page.querySelector('[data-slot="pulse-head"]');
const jobs = page.querySelector('[data-slot="pulse-jobs"]');
const attention = page.querySelector('[data-slot="pulse-attention"]');

let handlers;
// The control that lost the focus by being disabled, so that it gets the focus back
let waitingFocus = null;

const byTestId = (testId) => page.querySelector(`[data-testid="${CSS.escape(testId)}"]`);

const attentionOf = (now) =>
	shelfLoad === 'ready'
		? needsAttention({
				games: allGames,
				status: jobsStatus,
				bggConfigured,
				bggReachable,
				syncRunning,
				now,
			})
		: null;

export const pulseBadge = () => badgeOf(attentionOf(new Date()));

function context(now) {
	const config = { bggConfigured, bggReachable };
	const known = shelfLoad === 'ready' && jobsStatus !== null;
	return {
		banner: shelfLoad === 'ready' ? shelfBanner(config, jobsStatus, now) : null,
		jobs: known ? jobCards(jobsStatus, { bggConfigured, syncRunning }, now) : [],
		attention: attentionOf(now),
		dashboardUrl: DASHBOARD_URL,
		sync: {
			enabled: bggSyncEnabled,
			configured: bggConfigured,
			disabled: !bggReachable || syncRunning,
			label: syncRunning ? 'Syncing…' : 'Sync now',
			notice: syncNotice,
		},
	};
}

const errorHtml = (message) =>
	stateBox(
		'state-error',
		`<h2>Health unknown</h2><p>${esc(message)}</p><button type="button" class="pill primary" data-act="retry" data-testid="retry-load">Try again</button>`
	);

// A redraw keeps the focus and the open Details folds
function keepingState(draw) {
	const focused = document.activeElement;
	let testId = page.contains(focused) ? focused.dataset.testid : null;
	if (focused === document.body) testId = waitingFocus;
	const open = [...page.querySelectorAll('details[open] > summary')].map((summary) => summary.dataset.testid);
	draw();
	for (const summary of open) {
		const details = byTestId(summary)?.parentElement;
		if (details) details.open = true;
	}
	const target = testId ? byTestId(testId) : null;
	target?.focus({ preventScroll: true });
	waitingFocus = target?.disabled ? testId : null;
}

export function renderPulse() {
	if (currentRoute().tab !== 'pulse') {
		for (const slot of [head, jobs, attention]) slot.replaceChildren();
		waitingFocus = null;
		return;
	}
	const layout = isPhone() ? phone : desktop;
	const ctx = context(new Date());
	keepingState(() => {
		head.innerHTML = layout.headHtml(ctx);
		if (shelfLoad === 'loading') {
			jobs.innerHTML = layout.skeletonHtml();
			attention.replaceChildren();
		} else if (!ctx.attention) {
			jobs.innerHTML = errorHtml(shelfLoad === 'error' ? shelfLoadError : NO_STATUS);
			attention.replaceChildren();
		} else {
			jobs.innerHTML = layout.jobsHtml(ctx);
			attention.innerHTML = layout.attentionHtml(ctx);
		}
	});
}

const ACTIONS = {
	'sync-now': () => handlers.onSyncNow(),
	retry: () => handlers.onRetry(),
};

function onClick(event) {
	const control = event.target.closest('button[data-act]');
	if (control) ACTIONS[control.dataset.act]();
}

export function initPulseScreen(callbacks) {
	handlers = callbacks;
	page.addEventListener('click', onClick);
}
