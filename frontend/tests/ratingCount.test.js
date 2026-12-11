import { describe, expect, it } from 'vitest';
import { formatRatingCount, infoHeroUpdatedParts, ratingBadgeText, ratingCountText } from '../src/ratingCount.js';
import { createGame } from './factories/gameFactory.js';

describe('formatRatingCount', () => {
	it.each([
		[842, '842'],
		[52900, '52.9k'],
		[12000, '12k'],
		[1200000, '1.2M'],
		[2000000, '2M'],
	])('formats %i as %s', { tags: ['143UC6'] }, (count, text) => {
		expect(formatRatingCount(count)).toBe(text);
	});

	it.each([
		[0, '0'],
		[999, '999'],
		[1000, '1k'],
		[52949, '52.9k'],
		[52950, '53k'],
		[999949, '999.9k'],
		[999950, '1M'],
		[1000000, '1M'],
		[1250000, '1.3M'],
	])('rounds %i to %s', (count, text) => {
		expect(formatRatingCount(count)).toBe(text);
	});
});

describe('ratingCountText', () => {
	it.each([
		[1, '1 rating'],
		[842, '842 ratings'],
	])('reads a count of %i as %s', { tags: ['143UC7'] }, (count, text) => {
		expect(ratingCountText(count)).toBe(text);
	});
});

describe('infoHeroUpdatedParts', () => {
	const now = new Date(2026, 11, 4, 12, 0);
	const threeDaysAgo = new Date(2026, 11, 1, 12, 0).toISOString();

	it('holds the count and the refresh date', { tags: ['143UC9'] }, () => {
		const game = createGame({ bggRatingCount: 52900, lastChangedAt: threeDaysAgo });

		expect(infoHeroUpdatedParts(game, now)).toEqual({
			countText: '52.9k ratings',
			updatedText: 'Updated from BGG 3 days ago',
		});
	});

	it('holds the count alone for a game no refresh changed', { tags: ['143UC9'] }, () => {
		const game = createGame({ bggRatingCount: 52900, lastChangedAt: null });

		expect(infoHeroUpdatedParts(game, now)).toEqual({ countText: '52.9k ratings', updatedText: null });
	});

	it('is left out for a game with neither value', { tags: ['143UC9'] }, () => {
		const game = createGame({ bggRatingCount: null, lastChangedAt: null });

		expect(infoHeroUpdatedParts(game, now)).toBeNull();
	});

	it('holds the refresh date alone for a changed game with no count', { tags: ['143UC9'] }, () => {
		const game = createGame({ bggRatingCount: null, lastChangedAt: now.toISOString() });

		expect(infoHeroUpdatedParts(game, now)).toEqual({ countText: null, updatedText: 'Updated from BGG today' });
	});
});

describe('ratingBadgeText', () => {
	it.each([
		[7.4, 18400, '★ 7.4 · 18.4k'],
		[7.6, null, '★ 7.6'],
		[8.0, 842, '★ 8.0 · 842'],
	])('shows the rating %f with the count %s as %s', { tags: ['155UC4'] }, (rating, count, text) => {
		expect(ratingBadgeText(rating, count)).toBe(text);
	});
});
