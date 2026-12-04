const MS_PER_DAY = 86_400_000;

function calendarDay(date) {
	return Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()) / MS_PER_DAY;
}

const ago = (count, unit) => `${count} ${unit}${count === 1 ? '' : 's'} ago`;

export function relativeDate(date, now) {
	const days = calendarDay(now) - calendarDay(new Date(date));
	if (days <= 0) return 'today';
	if (days === 1) return 'yesterday';
	if (days < 7) return ago(days, 'day');
	if (days < 30) return ago(Math.floor(days / 7), 'week');
	if (days < 365) return ago(Math.floor(days / 30), 'month');
	return ago(Math.floor(days / 365), 'year');
}
