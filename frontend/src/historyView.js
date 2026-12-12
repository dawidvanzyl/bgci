import { METRIC_PLOT, availableMetrics, historyView, metricChart, metricName } from './metricHistory.js';
import { esc } from './helpers.js';
import { renderStackedChart } from './stackedChartView.js';

const LOADING = 'Loading history…';
const FAILED = 'Could not load the history for this game. Check that the app is running, then try again.';
const NO_SNAPSHOTS =
	'No history for this game yet. A snapshot is saved the next time a refresh from BGG changes its rating, weight, rating count or rank.';
const ONE_SNAPSHOT = 'No changes from BGG since this game was added. The charts show after the first change.';
const NO_VALUES = 'No values for this metric.';
const MARKED_COLUMNS = {
	rating: 'ratingMark',
	weight: 'weightMark',
	ratingCount: 'ratingCountMark',
	rank: 'rankMark',
};

function element(tag, className, text) {
	const node = document.createElement(tag);
	if (className) node.className = className;
	if (text !== undefined) node.textContent = text;
	return node;
}

function testElement(tag, testId, className, text) {
	const node = element(tag, className, text);
	node.dataset.testid = testId;
	return node;
}

function button(className, text) {
	const node = element('button', className, text);
	node.type = 'button';
	return node;
}

function errorState(onRetry) {
	const retry = button('pill sm', 'Try again');
	retry.addEventListener('click', onRetry);
	const block = testElement('div', 'history-state', 'hist-state');
	block.append(element('p', 'muted', FAILED), retry);
	return block;
}

function chartNode(snapshots, metric) {
	const chart = metricChart(snapshots, metric);
	if (!chart.enough) return testElement('p', 'history-no-values', 'muted', NO_VALUES);
	const { height, left, right, top, bottom } = METRIC_PLOT;
	// Room around the plot for the points at its edges
	const edge = 12;
	const places = chart.points.map((point) => `${point.x.toFixed(1)},${point.y.toFixed(1)}`).join(' ');
	const points = chart.points
		.map(
			(point) =>
				`<circle cx="${point.x.toFixed(1)}" cy="${point.y.toFixed(1)}" r="6" fill="var(--bg)" stroke="var(--accent)" stroke-width="3"><title>${esc(point.title)}</title></circle>`
		)
		.join('');
	const node = testElement('div', 'history-chart', 'chart');
	// The labels stay outside the svg, which scales with the panel and would scale their text with it
	node.innerHTML = `<div class="chart-plot">
		<span class="chart-top">${esc(chart.topText)}</span><span class="chart-bottom">${esc(chart.bottomText)}</span>
		<svg viewBox="${left - edge} 0 ${right - left + 2 * edge} ${height}" role="img" aria-label="${esc(chart.ariaLabel)}">
			<path d="M${left} ${bottom}H${right}M${left} ${top}H${right}" stroke="var(--line)" stroke-dasharray="4 6" />
			<polyline fill="none" stroke="var(--accent)" stroke-width="3" stroke-linejoin="round" points="${places}" />
			${points}
		</svg>
		<div class="chart-dates"><span>${esc(chart.firstDate)}</span><span>${esc(chart.lastDate)}</span></div>
	</div>`;
	return node;
}

function metricSwitch(metrics, chosen, className, onPick) {
	const group = element('div', className);
	group.setAttribute('role', 'group');
	group.setAttribute('aria-label', 'Metric');
	const buttons = metrics.map((metric) => {
		const node = button('', metricName(metric));
		node.dataset.testid = `metric-${metric}`;
		node.setAttribute('aria-pressed', String(metric === chosen));
		node.addEventListener('click', () => {
			for (const other of buttons) other.setAttribute('aria-pressed', String(other === node));
			onPick(metric);
		});
		return node;
	});
	group.append(...buttons);
	return group;
}

const valueElement = (text, className = '') => testElement('span', 'history-value', className, text);

const columnLabel = (text) => testElement('span', 'history-col-label', '', text);

function markElement(mark) {
	const node = testElement('span', 'history-mark', 'mk', mark.text);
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

function cell(tag, content, className) {
	const node = element(tag, className);
	if (content) node.appendChild(content);
	return node;
}

function headingRow(metrics) {
	const node = element('tr');
	node.append(cell('th', columnLabel('Date'), 'hist-text'), cell('th', columnLabel(''), 'hist-text'));
	for (const metric of metrics) {
		const label = columnLabel(metricName(metric));
		node.appendChild(cell('th', metric in MARKED_COLUMNS ? withMarkSlot(label) : label));
	}
	return node;
}

function snapshotRow(row, metrics) {
	const added = row.isAdded ? testElement('span', 'history-added', 'chip sent', 'Added') : null;
	const node = element('tr');
	node.append(cell('td', valueElement(row.date), 'hist-text'), cell('td', added, 'hist-text'));
	for (const metric of metrics) {
		const value = valueElement(row[metric], metric === 'rank' && !row.rankRanked ? 'muted' : '');
		node.appendChild(cell('td', metric in MARKED_COLUMNS ? withMarkSlot(value, row[MARKED_COLUMNS[metric]]) : value));
	}
	return node;
}

function snapshotTable(view, metrics, ui) {
	const table = testElement('table', 'history-table', 'hist');
	const head = element('thead');
	head.appendChild(headingRow(metrics));
	const body = element('tbody');
	body.append(...(ui.showAll ? view.rows : view.firstRows).map((row) => snapshotRow(row, metrics)));
	table.append(head, body);
	const wrap = element('div', 'hist-wrap');
	wrap.appendChild(table);
	if (view.showAllLabel && !ui.showAll) {
		const more = element('div', 'hist-more');
		const showAll = button('pill sm', view.showAllLabel);
		showAll.addEventListener('click', () => {
			ui.showAll = true;
			body.append(...view.moreRows.map((row) => snapshotRow(row, metrics)));
			more.remove();
		});
		more.appendChild(showAll);
		wrap.appendChild(more);
	}
	return wrap;
}

function folded(table, count, ui) {
	const details = element('details', 'mdet');
	details.open = ui.tableOpen;
	details.addEventListener('toggle', () => {
		ui.tableOpen = details.open;
	});
	details.append(testElement('summary', 'history-table-toggle', '', `Every snapshot · ${count}`), table);
	return details;
}

/**
 * Fills the History section from what the fetch gave. `ui` holds the chosen metric, Show all and the phone fold, so a
 * redraw keeps them.
 */
export function renderHistory(section, history, ui, { name, phone, isExpansion, onRetry }) {
	const heading = element('h2', '', 'History');
	if (history.status === 'loading') {
		section.replaceChildren(heading, testElement('p', 'history-state', 'muted', LOADING));
		return;
	}
	if (history.status === 'error') {
		section.replaceChildren(heading, errorState(onRetry));
		return;
	}
	const { snapshots } = history;
	if (snapshots.length === 0) {
		section.replaceChildren(heading, testElement('p', 'history-state', 'callout info', NO_SNAPSHOTS));
		return;
	}
	const metrics = availableMetrics(snapshots, { isExpansion });
	const view = historyView(snapshots);
	const table = snapshotTable(view, metrics, ui);
	const shownTable = phone ? folded(table, view.count, ui) : table;
	if (!view.showCharts) {
		section.replaceChildren(
			heading,
			testElement('p', 'history-one-snapshot', 'callout info', ONE_SNAPSHOT),
			shownTable
		);
		return;
	}
	const chosen = metrics.includes(ui.metric) ? ui.metric : 'all';
	const slot = element('div');
	const drawChart = (metric) => {
		if (metric === 'all') renderStackedChart(slot, snapshots, ui, { name, isExpansion, phone });
		else slot.replaceChildren(chartNode(snapshots, metric));
	};
	const choices = metricSwitch(['all', ...metrics], chosen, phone ? 'mseg' : 'seg', (metric) => {
		ui.metric = metric;
		drawChart(metric);
	});
	if (phone) {
		section.replaceChildren(heading, choices, slot, shownTable);
	} else {
		const head = element('div', 'phead');
		head.append(heading, choices);
		section.replaceChildren(head, slot, shownTable);
	}
	// The All chart measures its holder, so the slot is in the page first
	drawChart(chosen);
}
