import { relativeDate } from './relativeDate.js';

const MS_PER_MINUTE = 60_000;
const MINUTES_PER_HOUR = 60;
const HOURS_PER_DAY = 24;

const units = (count, unit) => `${count} ${unit}${count === 1 ? '' : 's'}`;

function timeAhead(ms) {
	const minutes = Math.max(1, Math.ceil(ms / MS_PER_MINUTE));
	if (minutes < MINUTES_PER_HOUR) return `in ${units(minutes, 'minute')}`;
	return `in ${units(Math.floor(minutes / MINUTES_PER_HOUR), 'hour')}`;
}

// A run that is already due starts soon, so it never reads as a time in the past
export const timeToNextRun = (nextRunAt, now) => relativeTime(Math.max(new Date(nextRunAt), now.getTime() + 1), now);

export function relativeTime(date, now) {
	const elapsed = now - new Date(date);
	if (elapsed < 0) return timeAhead(-elapsed);
	const minutes = Math.floor(elapsed / MS_PER_MINUTE);
	if (minutes < 1) return 'just now';
	if (minutes < MINUTES_PER_HOUR) return `${units(minutes, 'minute')} ago`;
	const hours = Math.floor(minutes / MINUTES_PER_HOUR);
	if (hours < HOURS_PER_DAY) return `${units(hours, 'hour')} ago`;
	return relativeDate(date, now);
}
