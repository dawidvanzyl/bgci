import {
	endedText,
	errorBadge,
	errorJobLabel,
	errorKey,
	failedGameLabel,
	nextRunText,
	refreshCounts,
	resultLabel,
	resultTone,
	runMessage,
	shownErrors,
	statusIcon,
	statusSentence,
	statusText,
	statusTitle,
} from './syncStatusText.js';

const WARNING_SIGN = '⚠︎';
const REQUEST_FAILED = 'Could not start the sync. Check that the app is running, then try again.';
const UNAVAILABLE = 'Sync status unavailable';
const UNAVAILABLE_SENTENCE = 'Could not load the sync status. Check that the app is running, then reload the page.';

let button;
let panel;
let status = null;
let notice = null;
let showAll = false;
const openRows = new Set();

function element(tag, className, text) {
	const el = document.createElement(tag);
	if (className) el.className = className;
	if (text !== undefined) el.textContent = text;
	return el;
}

function tagged(tag, className, testId, text) {
	const el = element(tag, className, text);
	el.dataset.testid = testId;
	return el;
}

function timed(el, time, format) {
	el.dataset.time = time;
	el.dataset.timeFormat = format;
	return el;
}

function setPanelOpen(open) {
	panel.hidden = !open;
	button.setAttribute('aria-expanded', String(open));
}

function setAttributeOrRemove(el, name, value) {
	if (value) el.setAttribute(name, value);
	else el.removeAttribute(name);
}

function applyTitle(now) {
	setAttributeOrRemove(button, 'title', statusTitle(status, now, notice));
	setAttributeOrRemove(button, 'aria-label', statusSentence(status, now));
}

function renderButton(now) {
	const text = element('span', null, statusText(status.membershipSync, now));
	const lastRun = status.membershipSync.lastRun;
	if (lastRun) timed(text, lastRun.endedAt, 'status');
	const parts = [text];
	const tone = statusIcon(status);
	if (tone) {
		const icon = tagged('span', `sync-status-icon sync-status-icon--${tone}`, 'sync-status-icon', WARNING_SIGN);
		icon.dataset.tone = tone;
		icon.setAttribute('aria-hidden', 'true');
		parts.push(icon);
	}
	button.replaceChildren(...parts);
	applyTitle(now);
	button.hidden = false;
}

function section(testId, title) {
	const el = tagged('section', 'sync-section', testId);
	el.appendChild(element('h3', 'exp-section-title', title));
	return el;
}

function resultBadge(result, label) {
	return tagged('span', `badge sync-result sync-result--${resultTone(result)}`, 'sync-result', label);
}

const separator = () => element('span', 'sep-dot', '·');

const metaLine = (testId, text) => tagged('div', 'sync-run-meta', testId, text);

function runLine(run, now) {
	const line = element('div', 'sync-run');
	if (!run) {
		line.appendChild(tagged('span', 'sync-empty', 'sync-no-run', 'No run yet'));
		return line;
	}
	const time = timed(tagged('span', null, 'sync-run-time', endedText(run.endedAt, now)), run.endedAt, 'ago');
	line.append(resultBadge(run.result, resultLabel(run.result)), separator(), time);
	return line;
}

function appendNextRun(el, nextRunAt, now) {
	const text = nextRunText(nextRunAt, now);
	if (text) el.appendChild(timed(metaLine('sync-next-run', text), nextRunAt, 'next'));
}

function membershipSection({ lastRun, nextRunAt }, now) {
	const el = section('sync-section-membership', 'Membership sync');
	el.appendChild(runLine(lastRun, now));
	const message = lastRun && runMessage(lastRun);
	if (message) el.appendChild(metaLine('sync-run-message', message));
	el.appendChild(element('div', 'sync-run-meta', 'Runs daily and when you click Sync BGG'));
	appendNextRun(el, nextRunAt, now);
	return el;
}

function refreshSection({ lastRun, nextRunAt }, now) {
	const el = section('sync-section-refresh', 'Refresh');
	el.appendChild(runLine(lastRun, now));
	if (lastRun) el.appendChild(metaLine('sync-refresh-counts', refreshCounts(lastRun)));
	appendNextRun(el, nextRunAt, now);
	return el;
}

function errorHead(error, now) {
	const head = element('div', 'sync-error-head');
	const time = timed(element('span', null, endedText(error.endedAt, now)), error.endedAt, 'ago');
	head.append(time, separator(), tagged('span', null, 'sync-error-job', errorJobLabel(error)));
	const badge = errorBadge(error);
	if (badge) head.append(' ', resultBadge(error.result, badge));
	return head;
}

function failedGameTags(failedGames) {
	const el = element('div', 'sync-error-games');
	el.append(...failedGames.map((game) => tagged('span', 'tag', 'sync-error-game', failedGameLabel(game))));
	return el;
}

function errorRow(error, now) {
	const key = errorKey(error);
	const row = tagged('li', 'sync-error-item', 'sync-error-item');
	const toggle = element('button', 'exp-toggle-btn', '▼');
	toggle.type = 'button';
	const summary = element('div', 'sync-error-summary');
	summary.append(errorHead(error, now), toggle);
	const message = tagged('div', 'sync-error-msg', 'sync-error-msg', error.message);
	const failedGames = error.failedGames.length > 0 ? failedGameTags(error.failedGames) : null;
	row.append(summary, message);
	if (failedGames) row.appendChild(failedGames);

	const applyOpen = () => {
		const open = openRows.has(key);
		const label = open ? 'Hide details' : 'Show details';
		row.classList.toggle('is-open', open);
		message.classList.toggle('sync-error-msg--clamp', !open);
		toggle.title = label;
		toggle.setAttribute('aria-label', label);
		toggle.setAttribute('aria-expanded', String(open));
		if (failedGames) failedGames.hidden = !open;
	};
	toggle.addEventListener('click', () => {
		if (!openRows.delete(key)) openRows.add(key);
		applyOpen();
	});
	applyOpen();
	return row;
}

function errorsSection({ recentErrors, errorCount }, now) {
	const el = section('sync-section-errors', 'Recent errors');
	if (recentErrors.length === 0) {
		el.appendChild(tagged('div', 'sync-empty', 'sync-errors-empty', 'No errors.'));
		return el;
	}
	const { rows, showAllLabel } = shownErrors(recentErrors, errorCount, showAll);
	const list = element('ul', 'sync-errors');
	list.append(...rows.map((error) => errorRow(error, now)));
	el.appendChild(list);
	if (showAllLabel) {
		const more = element('button', 'btn btn-secondary btn-sm sync-more', showAllLabel);
		more.type = 'button';
		more.addEventListener('click', () => {
			showAll = true;
			list.append(...recentErrors.slice(rows.length).map((error) => errorRow(error, new Date())));
			more.remove();
		});
		el.appendChild(more);
	}
	return el;
}

function renderPanel(now) {
	panel.replaceChildren(
		membershipSection(status.membershipSync, now),
		refreshSection(status.refresh, now),
		errorsSection(status, now)
	);
}

function forgetClosedRows() {
	const keys = new Set(status.recentErrors.map(errorKey));
	openRows.forEach((key) => {
		if (!keys.has(key)) openRows.delete(key);
	});
}

export function initSyncStatus() {
	button = document.getElementById('sync-status-line');
	panel = document.getElementById('sync-panel');
	button.addEventListener('click', (e) => {
		e.stopPropagation();
		if (status) setPanelOpen(panel.hidden);
	});
	// Capture, so that a control which stops its click still closes the panel
	document.addEventListener(
		'click',
		(e) => {
			const path = e.composedPath();
			if (!path.includes(panel) && !path.includes(button)) setPanelOpen(false);
		},
		true
	);
}

export function renderSyncStatus(next, now) {
	status = next;
	notice = null;
	forgetClosedRows();
	renderButton(now);
	renderPanel(now);
}

export function renderSyncStatusError() {
	status = null;
	notice = null;
	setPanelOpen(false);
	panel.replaceChildren();
	button.replaceChildren(element('span', null, UNAVAILABLE));
	button.title = UNAVAILABLE_SENTENCE;
	button.setAttribute('aria-label', UNAVAILABLE_SENTENCE);
	button.hidden = false;
}

export function showSyncRequestFailure(now) {
	if (!status) return;
	notice = REQUEST_FAILED;
	applyTitle(now);
}

const timeTexts = {
	status: (time, now) => statusText(status.membershipSync, now),
	ago: endedText,
	next: nextRunText,
};

export function refreshSyncTimes(now) {
	if (!status) return;
	[button, panel].forEach((root) => {
		root.querySelectorAll('[data-time]').forEach((el) => {
			el.textContent = timeTexts[el.dataset.timeFormat](el.dataset.time, now);
		});
	});
	applyTitle(now);
}
