import { esc } from './helpers.js';

const level = (key, label, max, range) => Object.freeze({ key, label, max, range });

export const WEIGHT_LEVELS = Object.freeze([
	level('apprentice', 'Apprentice', 1.5, '1.00–1.50'),
	level('journeyman', 'Journeyman', 2.4, '1.51–2.40'),
	level('adept', 'Adept', 3.4, '2.41–3.40'),
	level('expert', 'Expert', 4.2, '3.41–4.20'),
	level('grandmaster', 'Grandmaster', 5.0, '4.21–5.00'),
]);

export function weightLevel(weight) {
	return WEIGHT_LEVELS.find((candidate) => weight <= candidate.max) ?? WEIGHT_LEVELS[WEIGHT_LEVELS.length - 1];
}

export const weightVoteText = (level) => `${level} · ${WEIGHT_LEVELS[level - 1].label}`;

export const weightText = (weight) => Number(weight).toFixed(2);

function tooltipSentence(weight, emphasise) {
	const { label, range } = weightLevel(weight);
	return `BGG weight ${emphasise(weightText(weight))} / 5 · ${label} (${range})`;
}

export const weightTooltipText = (weight) => tooltipSentence(weight, (text) => text);

export function weightBadgeHtml(weight, tipId) {
	if (!weight) return '';
	const { key, label } = weightLevel(weight);
	const id = esc(tipId);
	const button = `<button type="button" class="badge badge-difficulty diff-level--${key}" data-testid="weight-badge" aria-haspopup="dialog" aria-expanded="false" aria-describedby="${id}" data-weight="${esc(weight)}">${label}</button>`;
	const sentence = tooltipSentence(weight, (text) => `<strong>${text}</strong>`);
	const tip = `<span class="tip" role="tooltip" data-testid="weight-tooltip" id="${id}">${sentence}</span>`;
	return `<span class="tip-host weight-host">${button}${tip}</span>`;
}

export function weightScaleModel(weight) {
	const current = weightLevel(weight);
	return {
		levels: WEIGHT_LEVELS.map(({ key, label, range }) => ({ key, label, range, isCurrent: key === current.key })),
		weightText: weightText(weight),
	};
}

const fits = (left, width, boundLeft, boundRight) => left >= boundLeft && left + width <= boundRight;

export function tipPlacement({ triggerLeft, triggerRight, tipWidth, boundLeft, boundRight }) {
	const centredLeft = (triggerLeft + triggerRight - tipWidth) / 2;
	if (fits(centredLeft, tipWidth, boundLeft, boundRight)) return 'center';
	return fits(triggerLeft, tipWidth, boundLeft, boundRight) ? 'start' : 'end';
}

export function scalePlacement({ triggerLeft, panelWidth, boundLeft, boundRight }) {
	return fits(triggerLeft, panelWidth, boundLeft, boundRight) ? 'start' : 'end';
}
