const escapeRegExp = (text: string): string => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/**
 * The rating line of a card after a BGG read: the given text, followed by "updated today" when the card also says that
 * the values changed today.
 */
export const refreshedRatingLine = (text: string): RegExp =>
	new RegExp(`^\\s*${escapeRegExp(text)}(?:\\s*· updated today)?\\s*$`);
