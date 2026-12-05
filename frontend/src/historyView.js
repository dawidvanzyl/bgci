import { fetchGameHistory } from './api.js';
import { chartModel, expansionHistoryLabel, historyView } from './metricHistory.js';
import { esc } from './helpers.js';

const LOADING = 'Loading history…';
const FAILED = 'Could not load the history for this game. Check that the app is running, then try again.';
const NO_SNAPSHOTS =
	'No history for this game yet. A snapshot is saved the next time a refresh from BGG changes its rating, weight, rating count or rank.';
const ONE_SNAPSHOT = 'No changes from BGG since this game was added. The charts show after the first change.';
const CHART_METRICS = ['rating', 'weight', 'ratingCount', 'rank'];

function element(tag, className, text) {
	const node = document.createElement(tag);
	if (className) node.className = className;
	if (text !== undefined) node.textContent = text;
	return node;
}

function button(className, text) {
	const node = element('button', className, text);
	node.type = 'button';
	return node;
}

function stateBlock(...children) {
	const block = element('div', 'hist-state');
	block.dataset.testid = 'history-state';
	block.append(...children);
	return block;
}

function loadingMessage() {
	const message = element('p', 'hist-msg', LOADING);
	message.dataset.testid = 'history-state';
	return message;
}

function errorState(onRetry) {
	const retry = button('btn btn-secondary btn-sm', 'Try again');
	retry.addEventListener('click', onRetry);
	return stateBlock(element('p', 'hist-msg', FAILED), retry);
}

const noSnapshotsState = () => stateBlock(element('p', 'hist-msg', NO_SNAPSHOTS));

function section(testId, title) {
	const node = element('section', 'exp-section');
	const heading = element('h4', 'exp-section-title', title);
	node.dataset.testid = testId;
	node.appendChild(heading);
	return { node, heading };
}

function chartSvg(chart) {
	const last = chart.points.length - 1;
	const line = chart.points.map((point) => `${point.x.toFixed(1)},${point.y.toFixed(1)}`).join(' ');
	const circle = (point, isLast) =>
		`<circle cx="${point.x.toFixed(1)}" cy="${point.y.toFixed(1)}" r="${isLast ? 3.5 : 2.5}" fill="var(--accent)"${isLast ? ' stroke="var(--surface)" stroke-width="1.5"' : ''}/>`;
	const circles = chart.points
		.map((point, index) => (index === last || chart.showPoints ? circle(point, index === last) : ''))
		.join('');
	const guide = (y) => `<line x1="0" y1="${y}" x2="260" y2="${y}" stroke="var(--border)" stroke-dasharray="2 3"/>`;
	const polyline = line
		? `<polyline points="${line}" fill="none" stroke="var(--accent)" stroke-width="2" vector-effect="non-scaling-stroke" stroke-linejoin="round"/>`
		: '';
	return `<svg viewBox="0 0 260 64" preserveAspectRatio="none" role="img" aria-label="${esc(chart.ariaLabel)}">${guide(5)}${guide(59)}${polyline}${circles}</svg>`;
}

function chartCard(chart) {
	const card = element('div', 'hist-chart');
	card.dataset.testid = 'history-chart';
	card.innerHTML = `
		<div class="hist-chart-head"><span class="hist-chart-name">${esc(chart.name)}</span><span class="hist-chart-now">${esc(chart.now)}</span></div>
		${chartSvg(chart)}
		<div class="hist-chart-axis"><span>${esc(chart.firstDate)}</span><span>${esc(chart.rangeText)}</span><span>${esc(chart.lastDate)}</span></div>
	`;
	return card;
}

function trendSection(snapshots, view) {
	const { node } = section('history-trend', 'Trend');
	if (view.showCharts) {
		const charts = element('div', 'hist-charts');
		charts.append(...CHART_METRICS.map((metric) => chartCard(chartModel(snapshots, metric))));
		node.appendChild(charts);
	} else {
		const message = element('p', 'hist-msg', ONE_SNAPSHOT);
		message.dataset.testid = 'history-trend-message';
		node.appendChild(message);
	}
	return node;
}

function testElement(tag, testId, className, text) {
	const node = element(tag, className, text);
	node.dataset.testid = testId;
	return node;
}

const valueElement = (text, className = '') => testElement('span', 'history-value', className, text);

const columnLabel = (text) => testElement('span', 'history-col-label', '', text);

function markElement(mark) {
	const node = testElement('span', 'history-mark', mark.tone === 'better' ? 'hist-up' : 'hist-down', mark.text);
	node.title = mark.title;
	node.dataset.tone = mark.tone;
	return node;
}

function withMarkSlot(content, mark) {
	const slot = testElement('span', 'history-slot', 'hist-slot');
	if (mark) slot.appendChild(markElement(mark));
	const node = element('span', 'hist-num');
	node.append(content, slot);
	return node;
}

function cell(...children) {
	const node = element('td');
	node.append(...children);
	return node;
}

function textCell(...children) {
	const node = cell(...children);
	node.className = 'hist-col-text';
	return node;
}

function snapshotRow(row, { withRank }) {
	const status = row.isAdded ? [testElement('span', 'history-added', 'badge', 'Added')] : [];
	const node = element('tr');
	node.append(
		textCell(valueElement(row.date)),
		textCell(...status),
		cell(withMarkSlot(valueElement(row.rating), row.ratingMark)),
		cell(valueElement(row.weight)),
		cell(valueElement(row.ratingCount))
	);
	if (withRank) {
		const rank = valueElement(row.rank, row.rankRanked ? '' : 'hist-none');
		node.appendChild(cell(withMarkSlot(rank, row.rankMark)));
	}
	return node;
}

function textHeading(text, className) {
	const node = element('th', `hist-col-text ${className}`);
	node.appendChild(columnLabel(text));
	return node;
}

function numberHeading(text) {
	const node = element('th');
	node.appendChild(columnLabel(text));
	return node;
}

function markedHeading(text) {
	const node = element('th');
	node.appendChild(withMarkSlot(columnLabel(text)));
	return node;
}

function headingRow({ withRank }) {
	const node = element('tr');
	node.append(
		textHeading('Date', 'hist-col-date'),
		textHeading('Status', 'hist-col-status'),
		markedHeading('Rating'),
		numberHeading('Weight'),
		numberHeading('Ratings')
	);
	if (withRank) node.appendChild(markedHeading('Rank'));
	return node;
}

function snapshotTable(rows, { withRank }) {
	const table = element('table', 'hist-table');
	table.dataset.testid = 'history-table';
	const head = element('thead');
	head.appendChild(headingRow({ withRank }));
	const body = element('tbody');
	body.append(...rows.map((row) => snapshotRow(row, { withRank })));
	table.append(head, body);
	const wrap = element('div', 'hist-table-wrap');
	wrap.appendChild(table);
	return { wrap, body };
}

function snapshotsSection(view) {
	const { node, heading } = section('history-snapshots', `Snapshots (${view.count})`);
	heading.dataset.testid = 'history-snapshots-title';
	const { wrap, body } = snapshotTable(view.firstRows, { withRank: true });
	node.appendChild(wrap);
	if (view.showAllLabel) {
		const more = element('div', 'hist-more');
		const showAll = button('btn btn-secondary btn-sm', view.showAllLabel);
		showAll.addEventListener('click', () => {
			body.append(...view.moreRows.map((row) => snapshotRow(row, { withRank: true })));
			more.remove();
		});
		more.appendChild(showAll);
		node.appendChild(more);
	}
	return node;
}

export async function renderHistoryTab(container, game, { isCurrent }) {
	container.replaceChildren(stateBlock(element('p', 'hist-msg', LOADING)));
	let snapshots;
	try {
		snapshots = await fetchGameHistory(game.id);
	} catch {
		if (isCurrent()) {
			container.replaceChildren(errorState(() => renderHistoryTab(container, game, { isCurrent })));
		}
		return;
	}
	if (!isCurrent()) return;
	if (snapshots.length === 0) {
		container.replaceChildren(noSnapshotsState());
		return;
	}
	const view = historyView(snapshots);
	container.replaceChildren(trendSection(snapshots, view), snapshotsSection(view));
}

function expansionLine(snapshots) {
	const [name, summary] = expansionHistoryLabel(snapshots).split(' · ');
	const label = element('span', 'exp-label');
	label.append(`${name} `, element('span', 'sep-dot', '·'), ` ${summary}`);
	const toggle = button('exp-toggle-btn', '▼');
	toggle.title = 'Show history';
	toggle.setAttribute('aria-label', 'Show history');
	toggle.setAttribute('aria-expanded', 'false');
	const line = element('div', 'hist-exp-line');
	line.dataset.testid = 'history-line';
	line.append(label, toggle);
	return { line, toggle };
}

function expansionBody(snapshots) {
	const body = element('div', 'hist-exp-body hidden');
	if (snapshots.length === 0) {
		body.appendChild(noSnapshotsState());
	} else {
		const { wrap } = snapshotTable(historyView(snapshots).rows, { withRank: false });
		wrap.classList.add('hist-flat');
		body.appendChild(wrap);
	}
	return body;
}

export async function renderExpansionHistory(slot, expansion) {
	slot.replaceChildren(loadingMessage());
	let snapshots;
	try {
		snapshots = await fetchGameHistory(expansion.id);
	} catch {
		slot.replaceChildren(errorState(() => renderExpansionHistory(slot, expansion)));
		return;
	}
	const { line, toggle } = expansionLine(snapshots);
	const body = expansionBody(snapshots);
	const box = element('div', 'hist-exp');
	box.append(line, body);
	line.addEventListener('click', () => {
		const open = box.classList.toggle('is-open');
		body.classList.toggle('hidden', !open);
		toggle.setAttribute('aria-expanded', String(open));
	});
	slot.replaceChildren(box);
}
