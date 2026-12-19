import { expect } from './expect';
import type { GamePage } from '../pages/GamePage';
import type { JobsDashboardPage } from '../pages/JobsDashboardPage';

/** The twelve ages of the age sheet, in order. */
export const ageOptions = [2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21] as const;

/** The Age cell value of an age vote. */
export const ageText = (n: number): string => `${n} and up`;

/** The note of the box age in the age sheet, for the box age of the known BGG values. */
export const ageBoxNoteText = 'The box says 10+';

const sendTimeoutMs = 30_000;

/**
 * Waits for a `BGG age vote` job on the Succeeded list, then reloads the game page until the age chip is gone.
 * The jobs dashboard page and the game page are two pages, so the game page is not left.
 */
export async function waitUntilAgeSent(gamePage: GamePage, dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.waitUntilSucceeded('BGG age vote');
	await expect
		.poll(
			async () => {
				await gamePage.reload();
				return gamePage.ageChip.count();
			},
			{ message: 'The age chip is gone after the send', timeout: sendTimeoutMs }
		)
		.toBe(0);
}

/** Reloads the game page until the age chip shows the word, or until there is no chip when `word` is `null`. */
export async function waitUntilAgeChip(gamePage: GamePage, word: string | null, timeout: number): Promise<void> {
	await expect
		.poll(
			async () => {
				await gamePage.reload();
				if ((await gamePage.ageChip.count()) === 0) {
					return null;
				}
				return ((await gamePage.ageChip.textContent()) ?? '').trim();
			},
			{ message: `The age chip is ${word ?? 'gone'}`, timeout }
		)
		.toBe(word);
}
