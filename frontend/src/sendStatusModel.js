export const VALUE_NAMES = {
	rating: { long: 'rating', short: 'Rating' },
	weight: { long: 'weight vote', short: 'Weight' },
	players: { long: 'player count vote', short: 'Player count' },
	age: { long: 'age vote', short: 'Age' },
};

const ACTION_LABELS = { retry: 'Retry now', cancel: 'Cancel send', cancelClear: 'Cancel clear' };

const SEND_FIELDS = [
	{ key: 'rating', value: 'ownerRating', status: 'ownerRatingStatus', waits: 'ownerRatingWaitsForBgg' },
	{ key: 'weight', value: 'ownerWeightVote', status: 'ownerWeightStatus', waits: 'ownerWeightWaitsForBgg' },
	{ key: 'age', value: 'ownerAgeVote', status: 'ownerAgeStatus', waits: 'ownerAgeWaitsForBgg' },
];

export function valueSends(game) {
	return SEND_FIELDS.filter(({ status }) => game[status] === 'pending' || game[status] === 'failed').map(
		({ key, value, status, waits }) => ({
			key,
			status: game[status],
			cleared: game[value] == null,
			waitsForBgg: Boolean(game[waits]),
		})
	);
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

export function statusCallout(sends, { bggReachable }) {
	const failed = sends.find((send) => send.status === 'failed');
	if (failed) return failedCallout(failed);
	const pending = sends.filter((send) => send.status === 'pending');
	if (!pending.length) return null;
	return !bggReachable || pending.some((send) => send.waitsForBgg) ? waitingCallout(pending.length) : null;
}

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

export function focusTargetAfterRedraw(key, present) {
	return [`yours-${key}-change`, `yours-${key}-add`, 'yours-heading'].find((testId) => present(testId)) ?? null;
}
