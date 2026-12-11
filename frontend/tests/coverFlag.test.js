import { describe, expect, it } from 'vitest';
import { FLAG_WORDS, coverFlag } from '../src/coverFlag.js';
import { createGame } from './factories/gameFactory.js';

describe('coverFlag', () => {
	it.each([
		['failed', 'stale', 'failed'],
		['failed', 'hand', 'failed'],
		['pending', 'stale', 'pending'],
		['pending', 'hand', 'pending'],
		['sent', 'stale', 'stale'],
		[null, 'hand', 'hand'],
		['sent', 'fresh', null],
	])('picks one flag for status %s and freshness %s', { tags: ['164UC4'] }, (bggStatus, freshness, expected) => {
		expect(coverFlag(createGame({ bggStatus }), freshness)).toBe(expected);
	});

	it('names each flag in words', { tags: ['164UC10'] }, () => {
		expect(FLAG_WORDS).toEqual({ failed: 'Failed', pending: 'Pending', stale: 'Old values', hand: 'By hand' });
	});
});
