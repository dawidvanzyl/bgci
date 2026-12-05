import { describe, expect, it } from 'vitest';
import { relativeTime } from '../src/relativeTime.js';

const now = new Date(2026, 11, 20, 12, 0, 0);
const SECOND = 1000;
const MINUTE = 60 * SECOND;
const HOUR = 60 * MINUTE;
const DAY = 24 * HOUR;
const at = (offset) => new Date(now.getTime() + offset).toISOString();

describe('relativeTime', () => {
	it.each([
		[30 * SECOND, 'just now'],
		[MINUTE, '1 minute ago'],
		[5 * MINUTE, '5 minutes ago'],
		[HOUR, '1 hour ago'],
		[5 * HOUR, '5 hours ago'],
		[DAY, 'yesterday'],
		[3 * DAY, '3 days ago'],
		[10 * DAY, '1 week ago'],
	])('reads a time %i ms ago as %s', { tags: ['145UC8'] }, (ago, text) => {
		expect(relativeTime(at(-ago), now)).toBe(text);
	});

	it.each([
		[30 * SECOND, 'in 1 minute'],
		[5 * MINUTE, 'in 5 minutes'],
		[4 * MINUTE + SECOND, 'in 5 minutes'],
		[HOUR, 'in 1 hour'],
		[22 * HOUR, 'in 22 hours'],
	])('reads a time %i ms ahead as %s', { tags: ['145UC8'] }, (ahead, text) => {
		expect(relativeTime(at(ahead), now)).toBe(text);
	});
});
