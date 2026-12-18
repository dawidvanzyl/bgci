import { expect } from './expect';
import type { MockBgg } from './mockBgg';
import type { GamePage } from '../pages/GamePage';
import type { JobsDashboardPage } from '../pages/JobsDashboardPage';

/** The chip text of a rating that waits for its send. */
export const pendingWord = 'Pending';

/** The chip text of a rating whose send failed. */
export const failedWord = 'Failed';

/** The Rating cell value of a rating that the owner cleared and whose send waits. */
export const clearedText = 'Cleared';

/** The Rating cell value of a game with no rating. */
export const addYoursText = '+ Add yours';

const sendTimeoutMs = 30_000;

/** Keeps every write to mock BGG waiting, so the rating send of the scenario waits. Call it after the add and the import. */
export async function holdRatingSend(mockBgg: MockBgg): Promise<void> {
	await mockBgg.holdWrites('all');
}

/**
 * Waits for a `BGG rating` job on the Succeeded list, then reloads the game page until the rating chip is gone.
 * The jobs dashboard page and the game page are two pages, so the game page is not left.
 */
export async function waitUntilRatingSent(gamePage: GamePage, dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.waitUntilSucceeded('BGG rating');
	await expect
		.poll(
			async () => {
				await gamePage.reload();
				return gamePage.ratingChip.count();
			},
			{ message: 'The rating chip is gone after the send', timeout: sendTimeoutMs }
		)
		.toBe(0);
}

/**
 * The owner rating that mock BGG holds for the game after its accepted rating writes: the rating of the last one, or
 * `null` when it cleared the rating. It is `undefined` while no rating write was accepted, so the seeded rating stands.
 */
export async function ownerRatingAfterWrites(mockBgg: MockBgg, bggId: number): Promise<number | null | undefined> {
	const writes = await mockBgg.ratingWrites(bggId);
	if (writes.length === 0) {
		return undefined;
	}
	const sent = writes[writes.length - 1].rating;
	return sent === undefined || sent === null || sent === 0 || sent === 'N/A' ? null : Number(sent);
}

/** Reloads the game page until the rating chip shows the word, or until there is no chip when `word` is `null`. */
export async function waitUntilRatingChip(gamePage: GamePage, word: string | null, timeout: number): Promise<void> {
	await expect
		.poll(
			async () => {
				await gamePage.reload();
				if ((await gamePage.ratingChip.count()) === 0) {
					return null;
				}
				return ((await gamePage.ratingChip.textContent()) ?? '').trim();
			},
			{ message: `The rating chip is ${word ?? 'gone'}`, timeout }
		)
		.toBe(word);
}

/** Makes mock BGG reject every rating write, saves a rating of 8 and waits until the chip reads `Failed`. */
export async function failRatingUntilFailed(gamePage: GamePage, mockBgg: MockBgg): Promise<void> {
	await mockBgg.failNextWrites(100);
	await gamePage.openRatingSheet();
	await gamePage.pickWhole(8);
	await gamePage.saveRating();
	await waitUntilRatingChip(gamePage, failedWord, 20_000);
}

/** Opens the rating sheet, picks 8 and saves. */
export async function saveRatingEight(gamePage: GamePage): Promise<void> {
	await gamePage.openRatingSheet();
	await gamePage.pickWhole(8);
	await gamePage.saveRating();
}

/** The rating attempts that reached mock BGG, with their outcome. */
export async function ratingOutcomes(mockBgg: MockBgg): Promise<(string | null)[]> {
	return (await mockBgg.attempts('rating')).map((attempt) => attempt.outcome);
}
