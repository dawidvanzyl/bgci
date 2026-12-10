import { nearestSnapshot, readoutValues, selectedIndex, stackedChart } from './stackedHistory.js';

const SVG = 'http://www.w3.org/2000/svg';
const KEY_STEPS = { ArrowLeft: -1, ArrowRight: 1 };

let redrawCurrent = () => {};
// A redraw changes the height of the holder, which an observer callback must not do in the same frame
const widthObserver = new ResizeObserver(() => requestAnimationFrame(() => redrawCurrent()));

function svgElement(tag, attributes = {}, testId = '') {
	const node = document.createElementNS(SVG, tag);
	for (const [name, value] of Object.entries(attributes)) node.setAttribute(name, value);
	if (testId) node.dataset.testid = testId;
	return node;
}

function svgText(text, attributes, testId) {
	const node = svgElement('text', attributes, testId);
	node.textContent = text;
	return node;
}

const keyLine = (metric, x1, x2, y) => svgElement('line', { class: `stack-line ${metric}`, x1, x2, y1: y, y2: y });

function labelNodes(row, narrow) {
	if (row.noValue) {
		const at = narrow ? { x: 48, y: row.top + 22 } : { x: 14, y: row.plotTop + 14 };
		return [svgText(`${row.name}${row.suffixText}`, { class: 'stack-label', ...at }, 'history-all-label')];
	}
	if (narrow) {
		const label = svgElement('text', { class: 'stack-label', x: 48, y: row.top + 22 }, 'history-all-label');
		const range = svgElement('tspan', { class: 'stack-range' }, 'history-all-range');
		range.textContent = row.rangeText;
		label.append(`${row.name} `, range, row.suffixText);
		return [label];
	}
	const name = { class: 'stack-label', x: 14, y: row.plotTop + 14 };
	const range = { class: 'stack-range', x: 48, y: row.plotTop + 34 };
	return [
		svgText(`${row.name}${row.suffixText}`, name, 'history-all-label'),
		svgText(row.rangeText, range, 'history-all-range'),
	];
}

function rowNode(row, narrow) {
	const group = svgElement('g', {}, `history-all-row-${row.metric}`);
	const key = narrow ? keyLine(row.metric, 16, 40, row.top + 18) : keyLine(row.metric, 14, 40, row.plotTop + 30);
	group.append(key, ...labelNodes(row, narrow));
	if (row.noValue) return group;
	const places = row.points.map((point) => `${point.x},${point.y}`).join(' ');
	group.append(
		svgElement('polyline', { class: `stack-line ${row.metric}`, points: places }, 'history-all-line'),
		...row.points.map((point) =>
			svgElement('circle', { class: `stack-point ${row.metric}`, cx: point.x, cy: point.y, r: 4 })
		)
	);
	return group;
}

function chartSvg(chart, selected, name) {
	const svg = svgElement(
		'svg',
		{
			viewBox: `0 0 ${chart.width} ${chart.height}`,
			role: 'img',
			tabindex: 0,
			'aria-label': `All metrics over time for ${name}. Use the left and right arrow keys to move between snapshots.`,
		},
		'history-all-chart'
	);
	const grid = chart.snapshotXs.map((x) =>
		svgElement('line', { class: 'stack-grid', x1: x, x2: x, y1: 4, y2: chart.bottom }, 'history-all-snapshot')
	);
	const x = chart.snapshotXs[selected];
	const guide = svgElement(
		'line',
		{ class: 'stack-guide', x1: x, x2: x, y1: 2, y2: chart.bottom + 2 },
		'history-all-guide'
	);
	const dateY = chart.height - 6;
	svg.append(
		...grid,
		...chart.rows.map((row) => rowNode(row, chart.narrow)),
		guide,
		svgText(chart.firstDate, { class: 'stack-date', x: chart.left, y: dateY }, 'history-all-first-date'),
		svgText(
			chart.lastDate,
			{ class: 'stack-date', x: chart.right, y: dateY, 'text-anchor': 'end' },
			'history-all-last-date'
		)
	);
	return { svg, guide };
}

function element(tag, className, text) {
	const node = document.createElement(tag);
	if (className) node.className = className;
	if (text !== undefined) node.textContent = text;
	return node;
}

function readoutEntry({ metric, name, text }) {
	const key = svgElement('svg', { viewBox: '0 0 22 8', 'aria-hidden': 'true' });
	key.append(keyLine(metric, 1, 21, 4));
	const entry = element('span', 'k');
	entry.dataset.testid = `history-all-readout-${metric}`;
	entry.append(key, `${name} `, element('b', '', text));
	return entry;
}

function separator() {
	const node = element('span', 'sep', '•');
	node.setAttribute('aria-hidden', 'true');
	return node;
}

function readoutNodes({ date, added, values }) {
	const heading = element('b', '', added ? `${date} · Added` : date);
	heading.dataset.testid = 'history-all-readout-date';
	const entries = values.flatMap((value, index) =>
		index === 0 ? [readoutEntry(value)] : [separator(), readoutEntry(value)]
	);
	return [heading, ...entries];
}

/**
 * Puts the chart of All and its readout into `slot`, which must be in the document. `ui.selected` keeps the picked
 * snapshot, so a redraw keeps it.
 */
export function renderStackedChart(slot, snapshots, ui, { name, isExpansion, phone }) {
	const holder = element('div', 'stack');
	holder.dataset.testid = 'history-all';
	const readout = element('div', 'readout');
	readout.dataset.testid = 'history-all-readout';
	readout.setAttribute('aria-live', 'polite');
	holder.append(readout);
	slot.replaceChildren(holder);

	let selected = selectedIndex(snapshots, ui.selected);
	let drawnWidth = 0;
	let svg = null;
	const showReadout = () => readout.replaceChildren(...readoutNodes(readoutValues(snapshots, selected, isExpansion)));

	function draw() {
		const width = holder.clientWidth;
		if (!holder.isConnected || width === 0 || width === drawnWidth) return;
		drawnWidth = width;
		const chart = stackedChart(snapshots, { isExpansion, width, phone });
		const { svg: next, guide } = chartSvg(chart, selected, name);

		const pick = (index) => {
			const picked = Math.max(0, Math.min(chart.snapshotXs.length - 1, index));
			// An unchanged readout is left alone, so a screen reader does not repeat it on every pointer move
			if (picked === selected) return;
			selected = picked;
			ui.selected = snapshots[snapshots.length - 1 - picked].takenAt;
			guide.setAttribute('x1', chart.snapshotXs[picked]);
			guide.setAttribute('x2', chart.snapshotXs[picked]);
			showReadout();
		};
		const pickAt = (event) => {
			const rect = next.getBoundingClientRect();
			pick(nearestSnapshot(chart.snapshotXs, ((event.clientX - rect.left) / rect.width) * chart.width));
		};
		next.addEventListener('pointermove', pickAt);
		next.addEventListener('click', pickAt);
		next.addEventListener('keydown', (event) => {
			const step = KEY_STEPS[event.key];
			// With a modifier the arrow belongs to the browser, such as Alt+Left for Back
			if (!step || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
			event.preventDefault();
			pick(selected + step);
		});

		const hadFocus = svg !== null && document.activeElement === svg;
		if (svg) svg.replaceWith(next);
		else holder.prepend(next);
		svg = next;
		if (hadFocus) next.focus({ preventScroll: true });
	}

	showReadout();
	draw();
	widthObserver.disconnect();
	redrawCurrent = draw;
	widthObserver.observe(holder);
}
