import { describe, expect, it } from 'vitest';
import {
	actionLabel,
	focusTargetAfterRedraw,
	sheetCallout,
	statusCallout,
	valueSends,
} from '../src/sendStatusModel.js';
import { createGame } from './factories/gameFactory.js';

const send = (key, status, overrides = {}) => ({ key, status, cleared: false, waitsForBgg: false, ...overrides });

describe('valueSends', () => {
	it('lists the unsent rating with its state', { tags: ['193UC13'] }, () => {
		const game = createGame({ bggId: 13, ownerRating: 8, ownerRatingStatus: 'failed' });

		expect(valueSends(game)).toEqual([{ key: 'rating', status: 'failed', cleared: false, waitsForBgg: false }]);
	});

	it('lists nothing for a sent rating', { tags: ['193UC13'] }, () => {
		expect(valueSends(createGame({ bggId: 13, ownerRating: 8, ownerRatingStatus: null }))).toEqual([]);
	});
});

describe('valueSends of a weight vote', () => {
	it('lists the unsent weight vote after the rating', { tags: ['194UC11'] }, () => {
		const game = createGame({
			bggId: 13,
			ownerRating: 8,
			ownerRatingStatus: 'pending',
			ownerWeightVote: null,
			ownerWeightStatus: 'failed',
		});

		expect(valueSends(game)).toEqual([
			{ key: 'rating', status: 'pending', cleared: false, waitsForBgg: false },
			{ key: 'weight', status: 'failed', cleared: true, waitsForBgg: false },
		]);
	});

	it('names the weight vote in the failed page callout', { tags: ['194UC11'] }, () => {
		const [weight] = valueSends(createGame({ bggId: 13, ownerWeightVote: 3, ownerWeightStatus: 'failed' }));

		const callout = statusCallout([weight], { bggReachable: true });

		expect(callout.key).toBe('weight');
		expect(callout.text).toBe('Your weight vote was not sent to BGG. Box Dragon tries again by itself.');
		expect(callout.phoneText).toBe('Weight not sent. Box Dragon retries.');
	});

	it('moves the focus to the weight cell after a redraw', { tags: ['193UC15'] }, () => {
		expect(focusTargetAfterRedraw('weight', (testId) => testId === 'yours-weight-change')).toBe('yours-weight-change');
		expect(focusTargetAfterRedraw('weight', (testId) => testId === 'yours-weight-add')).toBe('yours-weight-add');
	});
});

describe('statusCallout', () => {
	it('builds a fail callout with Retry now and Cancel send for one failed value', { tags: ['193UC10'] }, () => {
		const callout = statusCallout([send('players', 'failed')], { bggReachable: true });

		expect(callout.kind).toBe('failed');
		expect(callout.text).toBe('Your player count vote was not sent to BGG. Box Dragon tries again by itself.');
		expect(callout.phoneText).toBe('Player count not sent. Box Dragon retries.');
		expect(callout.actions.map((action) => actionLabel(action, callout))).toEqual(['Retry now', 'Cancel send']);
	});

	it('lets the failed value win over a pending one', { tags: ['193UC11'] }, () => {
		const callout = statusCallout([send('weight', 'pending'), send('age', 'failed')], { bggReachable: false });

		expect(callout.kind).toBe('failed');
		expect(callout.key).toBe('age');
	});

	it('counts two pending values while BGG is unreachable', { tags: ['193UC12'] }, () => {
		const callout = statusCallout([send('weight', 'pending'), send('age', 'pending')], { bggReachable: false });

		expect(callout.kind).toBe('pending');
		expect(callout.text).toBe(
			'2 changes wait to be sent to BGG. BGG is unreachable, so they wait and retry. Nothing is lost.'
		);
		expect(callout.phoneText).toBe('2 changes wait for BGG. Nothing is lost.');
	});

	it('words one waiting value in the singular', { tags: ['193UC12'] }, () => {
		const callout = statusCallout([send('rating', 'pending', { waitsForBgg: true })], { bggReachable: true });

		expect(callout.text).toBe(
			'1 change waits to be sent to BGG. BGG is unreachable, so it waits and retries. Nothing is lost.'
		);
		expect(callout.phoneText).toBe('1 change waits for BGG. Nothing is lost.');
	});

	it('shows no callout for pending values while BGG is reachable', { tags: ['193UC12'] }, () => {
		expect(statusCallout([send('rating', 'pending')], { bggReachable: true })).toBeNull();
		expect(statusCallout([], { bggReachable: false })).toBeNull();
	});

	it('offers Cancel clear for a failed clear', { tags: ['193UC14'] }, () => {
		const callout = statusCallout([send('age', 'failed', { cleared: true })], { bggReachable: true });

		expect(callout.text).toBe('Your age vote was not cleared on BGG. Box Dragon tries again by itself.');
		expect(callout.phoneText).toBe('Age not cleared. Box Dragon retries.');
		expect(callout.actions.map((action) => actionLabel(action, callout))).toEqual(['Retry now', 'Cancel clear']);
	});
});

describe('sheetCallout', () => {
	it('shows the pend callout with Cancel send for a pending value', { tags: ['193UC15'] }, () => {
		const callout = sheetCallout(send('rating', 'pending'), { phone: false });

		expect(callout.text).toBe('Not sent yet. It waits and retries.');
		expect(callout.actions.map((action) => actionLabel(action, callout))).toEqual(['Cancel send']);
		expect(sheetCallout(send('rating', 'pending'), { phone: true }).text).toBe('Not sent yet. It retries.');
	});

	it('shows the fail callout with Retry now and Cancel send for a failed value', { tags: ['193UC15'] }, () => {
		const callout = sheetCallout(send('rating', 'failed'), { phone: false });

		expect(callout.text).toBe('Not sent. Box Dragon tries again by itself.');
		expect(callout.actions.map((action) => actionLabel(action, callout))).toEqual(['Retry now', 'Cancel send']);
		expect(sheetCallout(send('rating', 'failed'), { phone: true }).text).toBe('Not sent. Box Dragon retries.');
	});

	it('shows no callout for a sent value', { tags: ['193UC15'] }, () => {
		expect(sheetCallout(undefined, { phone: false })).toBeNull();
	});
});

describe('focusTargetAfterRedraw', () => {
	it.each([
		['the change control', ['yours-rating-change', 'yours-rating-add', 'yours-heading'], 'yours-rating-change'],
		['the add control', ['yours-rating-add', 'yours-heading'], 'yours-rating-add'],
		['the Yours heading', ['yours-heading'], 'yours-heading'],
		['nothing', [], null],
	])('moves focus to %s', { tags: ['193UC15'] }, (_name, present, expected) => {
		expect(focusTargetAfterRedraw('rating', (testId) => present.includes(testId))).toBe(expected);
	});
});

describe('valueSends of an age vote', () => {
	it('lists the unsent age vote after the weight vote', { tags: ['195UC11'] }, () => {
		const sends = valueSends(
			createGame({
				bggId: 13,
				ownerWeightVote: 3,
				ownerWeightStatus: 'pending',
				ownerAgeVote: null,
				ownerAgeStatus: 'failed',
			})
		);

		expect(sends).toEqual([
			{ key: 'weight', status: 'pending', cleared: false, waitsForBgg: false },
			{ key: 'age', status: 'failed', cleared: true, waitsForBgg: false },
		]);
	});

	it('names the age vote in the failed page callout', { tags: ['195UC11'] }, () => {
		const [age] = valueSends(createGame({ bggId: 13, ownerAgeVote: 10, ownerAgeStatus: 'failed' }));

		const callout = statusCallout([age], { bggReachable: true });

		expect(callout.key).toBe('age');
		expect(callout.text).toBe('Your age vote was not sent to BGG. Box Dragon tries again by itself.');
	});

	it('reports a waiting age vote', { tags: ['195UC11'] }, () => {
		const [age] = valueSends(
			createGame({ bggId: 13, ownerAgeVote: 10, ownerAgeStatus: 'pending', ownerAgeWaitsForBgg: true })
		);

		expect(age.waitsForBgg).toBe(true);
	});
});
