import { expect } from './expect';
import type { MockBgg } from './mockBgg';
import type { GamePage } from '../pages/GamePage';
import type { JobsDashboardPage } from '../pages/JobsDashboardPage';

/** The five level texts of the weight sheet, from level 1 to level 5. */
export const weightLevelTexts = [
	'1 · Apprentice',
	'2 · Journeyman',
	'3 · Adept',
	'4 · Expert',
	'5 · Grandmaster',
] as const;

const sendTimeoutMs = 30_000;

/**
 * Waits for a `BGG weight vote` job on the Succeeded list, then reloads the game page until the weight chip is gone.
 * The jobs dashboard page and the game page are two pages, so the game page is not left.
 */
export async function waitUntilWeightSent(gamePage: GamePage, dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.waitUntilSucceeded('BGG weight vote');
	await expect
		.poll(
			async () => {
				await gamePage.reload();
				return gamePage.weightChip.count();
			},
			{ message: 'The weight chip is gone after the send', timeout: sendTimeoutMs }
		)
		.toBe(0);
}

/** Reloads the game page until the weight chip shows the word, or until there is no chip when `word` is `null`. */
export async function waitUntilWeightChip(gamePage: GamePage, word: string | null, timeout: number): Promise<void> {
	await expect
		.poll(
			async () => {
				await gamePage.reload();
				if ((await gamePage.weightChip.count()) === 0) {
					return null;
				}
				return ((await gamePage.weightChip.textContent()) ?? '').trim();
			},
			{ message: `The weight chip is ${word ?? 'gone'}`, timeout }
		)
		.toBe(word);
}

/**
 * The weight vote that mock BGG holds for the game after its accepted weight writes: the level of the last one, or
 * `null` when it cleared the vote. It is `undefined` while no weight write was accepted, so the seeded vote stands.
 */
export async function ownerWeightAfterWrites(mockBgg: MockBgg, bggId: number): Promise<number | null | undefined> {
	const writes = await mockBgg.weightWrites(bggId);
	if (writes.length === 0) {
		return undefined;
	}
	const sent = writes[writes.length - 1].level;
	return sent === 'clear' || sent === undefined ? null : sent;
}
