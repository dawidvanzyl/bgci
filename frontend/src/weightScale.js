import { scalePlacement, weightScaleModel } from './weightLevels.js';
import { horizontalBounds } from './tooltip.js';

const TITLE = 'Weight scale';
const SUBTITLE = 'Box Dragon levels from the BGG weight (1–5)';

let openBadge = null;
let openPanel = null;

function element(tag, className, testId, text) {
	const node = document.createElement(tag);
	if (className) node.className = className;
	if (testId) node.dataset.testid = testId;
	if (text !== undefined) node.textContent = text;
	return node;
}

function levelItem({ key, label, range, isCurrent }) {
	const item = element('li', `weight-scale-item diff-level--${key}`, 'weight-scale-level');
	const name = element('span', 'weight-scale-name', 'weight-scale-name', label);
	if (isCurrent) {
		item.classList.add('is-current');
		item.setAttribute('aria-current', 'true');
		name.appendChild(element('span', 'weight-scale-here', 'weight-scale-here', 'this game'));
	}
	item.append(
		element('span', 'weight-scale-swatch', 'weight-scale-swatch'),
		name,
		element('span', 'weight-scale-range', 'weight-scale-range', range)
	);
	return item;
}

function buildPanel({ levels, weightText }) {
	const panel = element('div', 'weight-scale', 'weight-scale');
	panel.setAttribute('role', 'dialog');
	panel.setAttribute('aria-label', TITLE);
	const head = element('div', 'weight-scale-head');
	head.append(
		element('div', 'weight-scale-title', 'weight-scale-title', TITLE),
		element('div', 'weight-scale-sub', 'weight-scale-sub', SUBTITLE)
	);
	const list = element('ul', 'weight-scale-list');
	list.append(...levels.map(levelItem));
	const foot = element('div', 'weight-scale-foot', 'weight-scale-foot', 'This game: BGG weight ');
	foot.appendChild(element('strong', '', '', weightText));
	panel.append(head, list, foot);
	// The panel sits inside a card, so its clicks must not reach the card
	panel.addEventListener('click', (e) => e.stopPropagation());
	return panel;
}

export function closeWeightScale() {
	if (!openPanel) return;
	openPanel.remove();
	openBadge.setAttribute('aria-expanded', 'false');
	openBadge.parentElement?.classList.remove('is-open');
	openPanel = null;
	openBadge = null;
}

export function toggleWeightScale(badge) {
	const wasOpen = openBadge === badge;
	closeWeightScale();
	if (wasOpen) return;
	const host = badge.parentElement;
	const panel = buildPanel(weightScaleModel(Number(badge.dataset.weight)));
	host.appendChild(panel);
	host.classList.add('is-open');
	badge.setAttribute('aria-expanded', 'true');
	openBadge = badge;
	openPanel = panel;
	const trigger = badge.getBoundingClientRect();
	const placement = scalePlacement({
		triggerLeft: trigger.left,
		triggerRight: trigger.right,
		panelWidth: panel.offsetWidth,
		...horizontalBounds(badge),
	});
	panel.classList.toggle('weight-scale--end', placement === 'end');
}

export function wireWeightBadge(root) {
	root.querySelectorAll('[data-testid="weight-badge"]').forEach((badge) =>
		badge.addEventListener('click', (e) => {
			e.stopPropagation();
			toggleWeightScale(badge);
		})
	);
}

export function initWeightScale() {
	// Capture, so that a control which stops its click still closes the scale
	document.addEventListener(
		'click',
		(e) => {
			if (!openPanel) return;
			const path = e.composedPath();
			if (!path.includes(openPanel) && !path.includes(openBadge)) closeWeightScale();
		},
		true
	);
	document.addEventListener('keydown', (e) => {
		if (e.key === 'Escape') closeWeightScale();
	});
}
