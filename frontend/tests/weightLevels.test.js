import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import {
	WEIGHT_LEVELS,
	weightBadgeHtml,
	weightLevel,
	weightScaleModel,
	weightTooltipText,
} from '../src/weightLevels.js';

const source = (name) => readFileSync(new URL(`../src/${name}`, import.meta.url), 'utf8');

const textOf = (html) => html.replace(/<[^>]+>/g, '');

describe('weight levels', () => {
	it('holds the five levels in order with their upper bounds and ranges', { tags: ['155UC1'] }, () => {
		expect(WEIGHT_LEVELS.map(({ label, max, range }) => [label, max, range])).toEqual([
			['Apprentice', 1.5, '1.00–1.50'],
			['Journeyman', 2.4, '1.51–2.40'],
			['Adept', 3.4, '2.41–3.40'],
			['Expert', 4.2, '3.41–4.20'],
			['Grandmaster', 5.0, '4.21–5.00'],
		]);
	});

	it.each(['shelfModel.js', 'gameModel.js'])(
		'is the only level list that %s uses, through an import',
		{ tags: ['155UC1'] },
		(name) => {
			const code = source(name);

			expect(code).toMatch(/import \{[^}]*\} from '\.\/weightLevels\.js';/);
			expect(code).not.toMatch(/max: 1\.5|'Apprentice'|'Grandmaster'/);
		}
	);

	it.each([
		[1.5, 'Apprentice'],
		[1.51, 'Journeyman'],
		[2.4, 'Journeyman'],
		[2.41, 'Adept'],
		[3.4, 'Adept'],
		[3.41, 'Expert'],
		[4.2, 'Expert'],
		[4.21, 'Grandmaster'],
		[5.0, 'Grandmaster'],
		[5.3, 'Grandmaster'],
	])('puts the weight %f in the level %s', { tags: ['155UC2'] }, (weight, label) => {
		expect(weightLevel(weight).label).toBe(label);
	});
});

describe('weight badge', () => {
	it.each([
		[1.54, 'BGG weight 1.54 / 5 · Journeyman (1.51–2.40)'],
		[2, 'BGG weight 2.00 / 5 · Journeyman (1.51–2.40)'],
		[1.5, 'BGG weight 1.50 / 5 · Apprentice (1.00–1.50)'],
	])('describes the weight %f with two decimals and the level range', { tags: ['155UC3'] }, (weight, text) => {
		expect(weightTooltipText(weight)).toBe(text);
	});

	it('shows the level, its colour class and the tooltip text', { tags: ['155UC3'] }, () => {
		const html = weightBadgeHtml(1.54, 't');

		expect(html).toContain('>Journeyman</button>');
		expect(html).toContain('diff-level--journeyman');
		expect(textOf(html)).toContain('BGG weight 1.54 / 5 · Journeyman (1.51–2.40)');
	});

	it('is absent for a game without a weight', { tags: ['155UC3'] }, () => {
		expect(weightBadgeHtml(null, 't')).toBe('');
	});

	it('marks only the level of the game in the scale', { tags: ['155UC3'] }, () => {
		const model = weightScaleModel(1.54);

		expect(model.levels.filter((level) => level.isCurrent).map((level) => level.label)).toEqual(['Journeyman']);
		expect(model.weightText).toBe('1.54');
	});
});
