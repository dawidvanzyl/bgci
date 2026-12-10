/** The five weight levels in their order. The colour is the one of the level name and of the swatch border. */
export const weightLevels = [
	{ name: 'Apprentice', range: '1.00–1.50', colour: 'rgb(158, 158, 158)' },
	{ name: 'Journeyman', range: '1.51–2.40', colour: 'rgb(76, 175, 80)' },
	{ name: 'Adept', range: '2.41–3.40', colour: 'rgb(33, 150, 243)' },
	{ name: 'Expert', range: '3.41–4.20', colour: 'rgb(156, 39, 176)' },
	{ name: 'Grandmaster', range: '4.21–5.00', colour: 'rgb(255, 152, 0)' },
] as const;

export type WeightLevelName = (typeof weightLevels)[number]['name'];

export const journeymanTooltip = 'BGG weight 1.54 / 5 · Journeyman (1.51–2.40)';

/** The level name and range of the Journeyman level, as a weight title ends. */
export const journeymanLevel = 'Journeyman (1.51–2.40)';
