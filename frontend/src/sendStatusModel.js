const VALUE_NAMES = {
	rating: { long: 'rating', short: 'Rating' },
	weight: { long: 'weight vote', short: 'Weight' },
	players: { long: 'player count vote', short: 'Player count' },
	age: { long: 'age vote', short: 'Age' },
};

const ACTION_LABELS = { retry: 'Retry now', cancel: 'Cancel send', cancelClear: 'Cancel clear' };

/** The unsent values of a game, each with its state. Only the rating can be sent today. */
export function valueSends(game) {
	const sends = [];
	if (game.ownerRatingStatus === 'pending' || game.ownerRatingStatus === 'failed') {
		sends.push({
			key: 'rating',
			status: game.ownerRatingStatus,
			cleared: game.ownerRating == null,
			waitsForBgg: Boolean(game.ownerRatingWaitsForBgg),
		});
	}
	return sends;
}

const cancelLabel = (send) => (send.cleared ? ACTION_LABELS.cancelClear : ACTION_LABELS.cancel);

function failedCallout(send) {
	const { long, short } = VALUE_NAMES[send.key];
	const did = send.cleared ? 'cleared' : 'sent';
	return {
		kind: 'failed',
		key: send.key,
		text: `Your ${long} was not ${did}${send.cleared ? ' on' : ' to'} BGG. Box Dragon tries again by itself.`,
		phoneText: `${short} not ${did}. Box Dragon retries.`,
		actions: ['retry', 'cancel'],
		cancelLabel: cancelLabel(send),
	};
}

function waitingCallout(count) {
	const one = count === 1;
	return {
		kind: 'pending',
		text: one
			? '1 change waits to be sent to BGG. BGG is unreachable, so it waits and retries. Nothing is lost.'
			: `${count} changes wait to be sent to BGG. BGG is unreachable, so they wait and retry. Nothing is lost.`,
		phoneText: one ? '1 change waits for BGG. Nothing is lost.' : `${count} changes wait for BGG. Nothing is lost.`,
	};
}

/**
 * The one callout for the unsent values. A failed value wins. Pending values show a callout only while BGG is
 * unreachable or a send waits for BGG.
 */
export function statusCallout(sends, { bggReachable }) {
	const failed = sends.find((send) => send.status === 'failed');
	if (failed) return failedCallout(failed);
	const pending = sends.filter((send) => send.status === 'pending');
	if (!pending.length) return null;
	return !bggReachable || pending.some((send) => send.waitsForBgg) ? waitingCallout(pending.length) : null;
}

/** The callout at the top of a value sheet: none for a sent value. */
export function sheetCallout(send, { phone }) {
	if (!send) return null;
	if (send.status === 'failed') {
		return {
			kind: 'failed',
			text: phone ? 'Not sent. Box Dragon retries.' : 'Not sent. Box Dragon tries again by itself.',
			actions: ['retry', 'cancel'],
			cancelLabel: ACTION_LABELS.cancel,
		};
	}
	return {
		kind: 'pending',
		text: phone ? 'Not sent yet. It retries.' : 'Not sent yet. It waits and retries.',
		actions: ['cancel'],
		cancelLabel: ACTION_LABELS.cancel,
	};
}

export const actionLabel = (action, callout) => (action === 'retry' ? ACTION_LABELS.retry : callout.cancelLabel);

/**
 * Where focus goes after a redraw took the focused control away: the value control of the same key, else the
 * add control, else the Yours heading.
 */
export function focusTargetAfterRedraw(key, present) {
	return [`yours-${key}-change`, `yours-${key}-add`, 'yours-heading'].find((testId) => present(testId)) ?? null;
}
