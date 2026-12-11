import { describe, expect, it } from 'vitest';
import { relativeDate } from '../src/relativeDate.js';

const now = new Date(2026, 11, 4, 12, 0);
const daysAgo = (days, hour = 12) => new Date(2026, 11, 4 - days, hour, 0).toISOString();

describe('relativeDate', () => {
	it.each([
		[0, 'today'],
		[1, 'yesterday'],
		[3, '3 days ago'],
		[14, '2 weeks ago'],
		[153, '5 months ago'],
		[731, '2 years ago'],
	])('reads a date %i days back as %s', { tags: ['143UC8'] }, (days, text) => {
		expect(relativeDate(daysAgo(days), now)).toBe(text);
	});

	it.each([
		[2, '2 days ago'],
		[6, '6 days ago'],
		[7, '1 week ago'],
		[29, '4 weeks ago'],
		[30, '1 month ago'],
		[364, '12 months ago'],
		[365, '1 year ago'],
	])('changes the unit at its edge: %i days back reads %s', (days, text) => {
		expect(relativeDate(daysAgo(days), now)).toBe(text);
	});

	it('counts calendar days, not periods of 24 hours', { tags: ['143UC8'] }, () => {
		expect(relativeDate(daysAgo(1, 23), now)).toBe('yesterday');
		expect(relativeDate(daysAgo(0, 0), new Date(2026, 11, 4, 23, 59))).toBe('today');
	});

	it('reads a future date as today', { tags: ['143UC8'] }, () => {
		expect(relativeDate(daysAgo(-2), now)).toBe('today');
	});
});
