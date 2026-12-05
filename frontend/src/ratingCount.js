import { relativeDate } from './relativeDate.js';

const inTenths = (count, unit) => Math.round(count / (unit / 10)) / 10;

export function formatRatingCount(count) {
	if (count < 1000) return String(count);
	const thousands = inTenths(count, 1000);
	if (thousands < 1000) return `${thousands}k`;
	return `${inTenths(count, 1_000_000)}M`;
}

export function ratingCountText(count) {
	return count === 1 ? '1 rating' : `${formatRatingCount(count)} ratings`;
}

export function ratingBadgeText(rating, count) {
	const text = `★ ${Number(rating).toFixed(1)}`;
	return count == null ? text : `${text} · ${formatRatingCount(count)}`;
}

export function infoHeroUpdatedParts(game, now) {
	const countText = game.bggRatingCount == null ? null : ratingCountText(game.bggRatingCount);
	const updatedText = game.lastChangedAt ? `Updated from BGG ${relativeDate(game.lastChangedAt, now)}` : null;
	return countText || updatedText ? { countText, updatedText } : null;
}
