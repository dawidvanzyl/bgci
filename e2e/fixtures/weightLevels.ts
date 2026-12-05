import type { CollectionPage } from '../pages/CollectionPage';

/** The five weight levels in their order. The colour is the one of the level name and of the swatch border. */
export const weightLevels = [
	{ name: 'Apprentice', range: '1.00–1.50', colour: 'rgb(158, 158, 158)' },
	{ name: 'Journeyman', range: '1.51–2.40', colour: 'rgb(76, 175, 80)' },
	{ name: 'Adept', range: '2.41–3.40', colour: 'rgb(33, 150, 243)' },
	{ name: 'Expert', range: '3.41–4.20', colour: 'rgb(156, 39, 176)' },
	{ name: 'Grandmaster', range: '4.21–5.00', colour: 'rgb(255, 152, 0)' },
] as const;

export type WeightLevelName = (typeof weightLevels)[number]['name'];

export const quietHarbour = 'Quiet Harbour';
export const journeymanTooltip = 'BGG weight 1.54 / 5 · Journeyman (1.51–2.40)';

/** Four hand games with the weight 1.54, enough to fill the four columns of Large icons at 1280px. */
export async function addFourJourneymanGames(collection: CollectionPage): Promise<void> {
	for (const name of [quietHarbour, 'North Pier', 'South Pier', 'East Pier']) {
		await collection.addGame({ name, weight: '1.54' });
	}
}
