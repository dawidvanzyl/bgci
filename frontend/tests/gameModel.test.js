import { describe, expect, it } from 'vitest';
import {
	creditRows,
	editPayload,
	gamePageModel,
	gameStatus,
	removalOrder,
	removeErrorText,
	ratingText,
	removeNote,
	saveErrorText,
	sendErrorText,
	valueErrorText,
	yoursTable,
} from '../src/gameModel.js';
import { createGame } from './factories/gameFactory.js';
import { createRefreshRun } from './factories/syncStatus.js';

const now = new Date('2026-12-04T12:00:00+00:00');
const onTime = { lastRun: createRefreshRun(), nextRunAt: '2026-12-05T04:30:00+00:00' };
const missed = {
	lastRun: createRefreshRun({ endedAt: '2026-12-03T04:31:00+00:00' }),
	nextRunAt: '2026-12-04T04:30:00+00:00',
};
const unread = { ...onTime, lastRun: createRefreshRun({ failedGames: [{ bggId: 13, name: 'Catan' }] }) };

const modelOf = (game, { games = [game], refresh = onTime, bggReachable = true, yoursOpen = false } = {}) =>
	gamePageModel(game, games, { refresh, now, config: { bggReachable }, yoursOpen });

const bggGame = (overrides) => createGame({ bggId: 13, ...overrides });

describe('gameStatus', () => {
	it.each([
		['sent', 'Sent', { bggId: 13, bggStatus: 'sent' }],
		['sent', 'Sent', { bggId: 13, bggStatus: null }],
		['pending', 'Pending', { bggId: 13, bggStatus: 'pending' }],
		['failed', 'Failed', { bggId: 13, bggStatus: 'failed' }],
		['hand', 'By hand', {}],
	])('reads %s as %s', { tags: ['165UC1'] }, (key, word, fields) => {
		expect(gameStatus(createGame(fields))).toEqual({ key, word });
	});
});

describe('the callout of a game page', () => {
	it('puts a failed add before old values', { tags: ['165UC2'] }, () => {
		expect(modelOf(bggGame({ bggStatus: 'failed' }), { refresh: unread }).callout).toEqual({ kind: 'failed' });
	});

	it.each([
		[true, 'Waiting to be sent to BGG. This takes a few seconds.'],
		[false, 'Waiting to be sent to BGG. BGG is unreachable, so it waits and retries.'],
	])('puts a pending write before old values, with BGG reachable %s', { tags: ['165UC2'] }, (bggReachable, text) => {
		const model = modelOf(bggGame({ bggStatus: 'pending' }), { refresh: unread, bggReachable });

		expect(model.callout).toEqual({ kind: 'pending', text });
	});

	it.each([
		[unread, 'Last refresh could not read it.'],
		[missed, 'A refresh was missed.'],
	])('says why the values are old', { tags: ['165UC3'] }, (refresh, text) => {
		expect(modelOf(bggGame(), { refresh }).callout).toEqual({ kind: 'stale', text });
	});

	it('shows none for a sent game with fresh values and for a game added by hand', { tags: ['165UC2'] }, () => {
		expect(modelOf(bggGame()).callout).toBeNull();
		expect(modelOf(createGame(), { refresh: missed }).callout).toBeNull();
	});
});

const tableOf = (game) => modelOf(game).bggTable;
const cellOf = (game, key) => tableOf(game).cells.find((cell) => cell.key === key);

const fullGame = (overrides) =>
	bggGame({
		bggRating: 7.14,
		bggRatingCount: 108000,
		bggWeight: 2.32,
		minPlayers: 2,
		maxPlayers: 7,
		minAge: 10,
		bggBestPlayerCounts: ['4', '5'],
		bggCommunityAge: 8,
		...overrides,
	});

describe('the BGG table of a game page', () => {
	it('has the four cells with their notes', { tags: ['190UC7'] }, () => {
		const cells = tableOf(fullGame()).cells.map(({ key, label, value, note }) => ({ key, label, value, note }));

		expect(cells).toEqual([
			{ key: 'rating', label: 'Rating', value: '7.1', note: '108k ratings' },
			{ key: 'weight', label: 'Weight', value: '2.32', note: 'Journeyman' },
			{ key: 'players', label: 'Player count', value: 'Best with 4, 5', note: 'The box says 2–7' },
			{ key: 'age', label: 'Age', value: '8 and up', note: 'The box says 10+' },
		]);
		expect(cellOf(fullGame(), 'weight').title).toBe('BGG weight 2.32 / 5 · Journeyman (1.51–2.40)');
	});

	it('reads a plus row as BGG writes it', { tags: ['190UC7'] }, () => {
		expect(cellOf(fullGame({ bggBestPlayerCounts: ['8+'] }), 'players').value).toBe('Best with 8+');
	});

	it.each([
		['players', { bggBestPlayerCounts: [] }, 'The box says 2–7'],
		['players', { bggBestPlayerCounts: undefined }, 'The box says 2–7'],
		['age', { bggCommunityAge: null }, 'The box says 10+'],
		['age', { bggCommunityAge: undefined }, 'The box says 10+'],
	])(
		'reads No BGG votes yet in the %s cell with no votes and keeps the box note',
		{ tags: ['190UC8'] },
		(key, fields, note) => {
			const cell = cellOf(fullGame(fields), key);

			expect(cell).toMatchObject({ value: 'No BGG votes yet', noVotes: true, note });
		}
	);

	it('leaves out the rating cell when the game has no rating', { tags: ['190UC9'] }, () => {
		const keys = tableOf(fullGame({ bggRating: null })).cells.map((cell) => cell.key);

		expect(keys).toEqual(['weight', 'players', 'age']);
	});

	it('leaves out the weight cell when the game has no weight', { tags: ['190UC9'] }, () => {
		const keys = tableOf(fullGame({ bggWeight: null })).cells.map((cell) => cell.key);

		expect(keys).toEqual(['rating', 'players', 'age']);
	});

	it('shows no dash or empty value in any cell', { tags: ['190UC9'] }, () => {
		const game = bggGame({ bggRating: null, bggWeight: null, minPlayers: null, minAge: null });

		for (const cell of tableOf(game).cells) {
			expect(cell.value).not.toMatch(/^\s*[-–—]?\s*$/);
			expect(cell.note).toBeNull();
		}
	});

	it('has no table for a game added by hand', { tags: ['190UC11'] }, () => {
		expect(modelOf(createGame()).bggTable).toBeNull();
	});

	it(
		'gives the rating note the count and a change today, and the phone note the count only',
		{ tags: ['165UC4'] },
		() => {
			const rating = cellOf(
				fullGame({ bggRating: 7.14, bggRatingCount: 52900, lastChangedAt: '2026-12-04T07:00:00+00:00' }),
				'rating'
			);

			expect(rating.note).toBe('52.9k ratings · updated today');
			expect(rating.phoneNote).toBe('52.9k ratings');
		}
	);

	it('gives the phone rating note nothing when the count is missing', { tags: ['165UC4'] }, () => {
		const rating = cellOf(fullGame({ bggRatingCount: null, lastChangedAt: '2026-12-04T07:00:00+00:00' }), 'rating');

		expect(rating.note).toBe('updated today');
		expect(rating.phoneNote).toBeNull();
	});

	it('gives the rating note no change for a change on an earlier day', { tags: ['165UC4'] }, () => {
		const rating = cellOf(fullGame({ bggRatingCount: null, lastChangedAt: '2026-12-01T07:00:00+00:00' }), 'rating');

		expect(rating.note).toBeNull();
	});

	it('gives one number when the box range has equal ends', { tags: ['165UC4'] }, () => {
		expect(cellOf(fullGame({ minPlayers: 2, maxPlayers: 2 }), 'players').note).toBe('The box says 2');
	});
});

describe('the line under the name', () => {
	it.each([
		['a year and a play time', { year: 2010, playTimeMinutes: 30 }, '2010 • 30 min'],
		['no year', { year: null, playTimeMinutes: 30 }, '30 min'],
		['no play time', { year: 2010, playTimeMinutes: null }, '2010'],
		['neither', { year: null, playTimeMinutes: null }, ''],
	])('reads %s', { tags: ['190UC10'] }, (_, fields, line) => {
		expect(modelOf(createGame(fields)).line).toBe(line);
	});
});

describe('the freshness line of a game page', () => {
	it.each([
		['a fresh game', onTime, 'Read from BGG · next refresh in 16 hours'],
		['an unread game', unread, 'Last refresh could not read it. · next refresh in 16 hours'],
		['a missed refresh', missed, 'A refresh was missed. · next refresh in 1 minute'],
		['no schedule', { ...onTime, nextRunAt: null }, 'Read from BGG'],
		['no job status', null, 'Read from BGG'],
	])('reads for %s', { tags: ['165UC5'] }, (_, refresh, text) => {
		expect(modelOf(bggGame(), { refresh }).freshness).toBe(text);
	});

	it('says a game added by hand has no BGG values', { tags: ['165UC5'] }, () => {
		expect(modelOf(createGame()).freshness).toBe('Added by hand. No BGG values.');
	});
});

describe('the family of a game page', () => {
	const base = createGame({ name: 'Harbour Lights' });
	const storm = createGame({ name: 'Harbour Lights: Storm', parentGameId: base.id });
	const night = createGame({ name: 'Harbour Lights: Night', parentGameId: base.id });
	const games = [storm, base, night];

	it('lists the owned expansions of a base game by name', { tags: ['165UC6'] }, () => {
		const model = modelOf(base, { games });

		expect(model.ownedExpansions).toEqual([night, storm]);
		expect(model.expansionCount).toBe(2);
		expect(model.parent).toBeNull();
	});

	it('finds the base game of an expansion, and none for an orphan', { tags: ['165UC6'] }, () => {
		expect(modelOf(storm, { games }).parent).toBe(base);
		expect(modelOf(storm, { games: [storm] }).parent).toBeNull();
	});

	it('removes the expansions before their base game', { tags: ['165UC7'] }, () => {
		expect(removalOrder(base, games)).toEqual([night.id, storm.id, base.id]);
		expect(removalOrder(storm, games)).toEqual([storm.id]);
	});
});

describe('removeNote', () => {
	const expansions = (count, fields) => Array.from({ length: count }, () => createGame(fields));
	const bggExpansions = 'Its BGG expansions are also removed from your BGG collection.';
	const bggRemove = 'It is also removed from your BGG collection. You cannot add it again until that remove is done.';

	it.each([
		['a game added by hand', {}, 0, 'This cannot be undone.'],
		['one expansion', {}, 1, 'Its 1 expansion goes too. This cannot be undone.'],
		['several expansions', {}, 2, 'Its 2 expansions go too. This cannot be undone.'],
		['a BGG game', { bggId: 13 }, 0, bggRemove],
		['a BGG game with expansions', { bggId: 13 }, 3, `Its 3 expansions go too. ${bggRemove}`],
		['a failed add', { bggId: 13, bggStatus: 'failed' }, 0, 'This cannot be undone.'],
	])('says what goes for %s', { tags: ['165UC8'] }, (_, fields, count, text) => {
		expect(removeNote(createGame(fields), expansions(count))).toBe(text);
	});

	it.each([
		['a game added by hand', {}],
		['a failed add', { bggId: 13, bggStatus: 'failed' }],
	])('says that the BGG expansions of %s leave the BGG collection', { tags: ['165UC8'] }, (_, fields) => {
		const note = removeNote(createGame(fields), [createGame(), createGame({ bggId: 325, bggStatus: 'pending' })]);

		expect(note).toBe(`Its 2 expansions go too. ${bggExpansions} This cannot be undone.`);
	});

	it('does not say it for expansions whose add failed', { tags: ['165UC8'] }, () => {
		const note = removeNote(createGame(), expansions(2, { bggId: 325, bggStatus: 'failed' }));

		expect(note).toBe('Its 2 expansions go too. This cannot be undone.');
	});

	it('does not say it for a BGG game, whose own sentence covers the remove', { tags: ['165UC8'] }, () => {
		const note = removeNote(createGame({ bggId: 13 }), expansions(1, { bggId: 325 }));

		expect(note).not.toContain(bggExpansions);
	});
});

describe('editPayload', () => {
	const game = createGame({
		description: 'A quiet game.',
		categories: ['Nature'],
		coverImageUrl: 'https://example.test/cover.jpg',
		playTimeMinutes: 60,
		minPlayTimeMinutes: 30,
		maxPlayTimeMinutes: 90,
	});
	const unchanged = {
		name: game.name,
		year: String(game.year),
		playTime: '60',
		minPlayers: String(game.minPlayers),
		maxPlayers: String(game.maxPlayers),
		weight: String(game.bggWeight),
	};

	it('replaces the six form values and keeps every other stored field', { tags: ['165UC10'] }, () => {
		const payload = editPayload(game, {
			name: ' New name ',
			year: '2015',
			playTime: '60',
			minPlayers: '1',
			maxPlayers: '',
			weight: '3.5',
		});

		expect(payload).toMatchObject({
			name: 'New name',
			year: 2015,
			minPlayers: 1,
			maxPlayers: null,
			bggWeight: 3.5,
			description: 'A quiet game.',
			categories: ['Nature'],
			coverImageUrl: 'https://example.test/cover.jpg',
			minPlayTimeMinutes: 30,
			maxPlayTimeMinutes: 90,
		});
	});

	it('clears the shortest and longest time only when the play time changed', { tags: ['165UC10'] }, () => {
		const payload = editPayload(game, { ...unchanged, playTime: '45' });

		expect(payload).toMatchObject({ playTimeMinutes: 45, minPlayTimeMinutes: null, maxPlayTimeMinutes: null });
	});

	it('keeps them when there was no play time and none is typed', { tags: ['165UC10'] }, () => {
		const noPlayTime = createGame({ playTimeMinutes: null, maxPlayTimeMinutes: 90 });

		expect(editPayload(noPlayTime, { ...unchanged, playTime: '' }).maxPlayTimeMinutes).toBe(90);
	});
});

describe('the error texts of a game page', () => {
	it('gives the read-only reason for the refused update of a BGG game', { tags: ['165UC11'] }, () => {
		expect(saveErrorText(new Error('{"reason":"bgg-game-read-only"}'))).toBe(
			'BGG games are read-only. The nightly refresh keeps their values.'
		);
	});

	it.each(['Internal server error', '{"reason":"other"}', 'Failed to fetch'])(
		'shows no server text for the save failure "%s"',
		{ tags: ['165UC11'] },
		(message) => {
			expect(saveErrorText(new Error(message))).toBe(
				'The game was not saved. Check that the app is running, then try again.'
			);
		}
	);

	it('says whether a failed remove removed a part', { tags: ['165UC11'] }, () => {
		expect(removeErrorText(0)).toBe('The game was not removed. Check that the app is running, then try again.');
		expect(removeErrorText(2)).toBe('Not everything was removed. Check that the app is running, then try again.');
	});
});

describe('creditRows', () => {
	const names = (n, role) => Array.from({ length: n }, (_, i) => `${role} ${i + 1}`);

	it('shows each role that has names, with a singular label for one name', { tags: ['181UC8'] }, () => {
		const game = createGame({ designers: ['Mara Holt', 'Teo Lindqvist'], artists: [], publishers: ['Lantern Row'] });

		expect(creditRows(game, { limit: 3 })).toEqual([
			{ key: 'designers', label: 'Designers', shown: ['Mara Holt', 'Teo Lindqvist'], more: 0, expanded: false },
			{ key: 'publishers', label: 'Publisher', shown: ['Lantern Row'], more: 0, expanded: false },
		]);
	});

	it('hides the names past the limit and counts them', { tags: ['181UC8'] }, () => {
		const [row] = creditRows(createGame({ designers: [], artists: [], publishers: names(12, 'P') }), { limit: 3 });

		expect(row).toMatchObject({ shown: ['P 1', 'P 2', 'P 3'], more: 9, expanded: false });
	});

	it('shows every name of an open role', { tags: ['181UC8'] }, () => {
		const game = createGame({ designers: names(5, 'D'), artists: names(7, 'A'), publishers: [] });

		const [designers, artists] = creditRows(game, { limit: 2, open: new Set(['designers']) });

		expect(designers).toMatchObject({ shown: names(5, 'D'), more: 3, expanded: true });
		expect(artists).toMatchObject({ shown: ['A 1', 'A 2'], more: 5, expanded: false });
	});

	it('gives no rows for a game without credits', { tags: ['181UC8'] }, () => {
		expect(creditRows(createGame({ designers: undefined, artists: [], publishers: [] }), { limit: 3 })).toEqual([]);
	});
});

describe('the Yours table', () => {
	const ownerGame = (overrides) =>
		bggGame({ ownerRating: null, ownerWeightVote: null, ownerBestPlayerCounts: [], ownerAgeVote: null, ...overrides });
	const yoursOf = (game) => modelOf(game).yoursTable;

	it('has the four cells with their labels and values', { tags: ['191UC14'] }, () => {
		const table = yoursOf(
			ownerGame({ ownerRating: 8.5, ownerWeightVote: 2, ownerBestPlayerCounts: ['4'], ownerAgeVote: 10 })
		);

		expect(table.cells.map(({ key, label, value }) => ({ key, label, value }))).toEqual([
			{ key: 'rating', label: 'Rating', value: '8.5' },
			{ key: 'weight', label: 'Weight', value: '2 · Journeyman' },
			{ key: 'players', label: 'Player count', value: 'Best with 4' },
			{ key: 'age', label: 'Age', value: '10 and up' },
		]);
		expect(table.emptyText).toBeNull();
	});

	it('joins several best counts', { tags: ['191UC14'] }, () => {
		const table = yoursOf(ownerGame({ ownerBestPlayerCounts: ['2', '3', 'More than 6'] }));

		expect(table.cells.find(({ key }) => key === 'players').value).toBe('Best with 2, 3, More than 6');
	});

	it.each([
		[7.3, '7.3'],
		[7.25, '7.25'],
		[8, '8.0'],
		[8.5, '8.5'],
		['9', '9.0'],
	])('shows the rating %s as %s', { tags: ['191UC15'] }, (rating, text) => {
		expect(ratingText(rating)).toBe(text);
		expect(yoursOf(ownerGame({ ownerRating: rating })).cells[0].value).toBe(text);
	});

	it('leaves out the player count cell of the values I do not have', { tags: ['191UC16'] }, () => {
		const table = yoursOf(ownerGame({ ownerRating: 8.5 }));

		expect(table.cells.map(({ key, label, value }) => ({ key, label, value }))).toEqual([
			{ key: 'rating', label: 'Rating', value: '8.5' },
			{ key: 'weight', label: 'Weight', value: '+ Add yours' },
			{ key: 'age', label: 'Age', value: '+ Add yours' },
		]);
		expect(table.emptyText).toBeNull();
	});

	it('is the one line with no cells when none of the four values exists', { tags: ['191UC17'] }, () => {
		const table = yoursOf(ownerGame({}));

		expect(table.cells).toEqual([]);
		expect(table.emptyText).toBe('You have not rated or voted on this game yet.');
	});

	it('is the one line for a game that the API sent with no owner fields', { tags: ['191UC17'] }, () => {
		expect(yoursTable(bggGame()).emptyText).toBe('You have not rated or voted on this game yet.');
	});

	it('has no table for a game added by hand', { tags: ['191UC18'] }, () => {
		expect(modelOf(createGame()).yoursTable).toBeNull();
	});

	it('gives a rating a Change control and a Pending chip only while its send waits', { tags: ['192UC15'] }, () => {
		const waiting = yoursOf(ownerGame({ ownerRating: 8, ownerRatingStatus: 'pending' })).cells[0];
		const sent = yoursOf(ownerGame({ ownerRating: 8, ownerRatingStatus: null })).cells[0];

		expect(waiting).toEqual({
			key: 'rating',
			label: 'Rating',
			value: '8.0',
			control: 'change',
			chip: { key: 'pending', word: 'Pending' },
		});
		expect(sent).toMatchObject({ value: '8.0', control: 'change', chip: null });
	});

	it(
		'shows a cleared rating whose send waits as Cleared with a Pending chip and no control',
		{ tags: ['192UC16'] },
		() => {
			const cell = yoursOf(ownerGame({ ownerRating: null, ownerRatingStatus: 'pending' })).cells[0];

			expect(cell).toEqual({
				key: 'rating',
				label: 'Rating',
				value: 'Cleared',
				control: null,
				chip: { key: 'pending', word: 'Pending' },
			});
		}
	);

	it(
		'offers + Add yours for a missing rating beside another value and gives the other values no control',
		{ tags: ['192UC17'] },
		() => {
			const table = yoursOf(ownerGame({ ownerWeightVote: 2 }));

			expect(table.cells[0]).toEqual({
				key: 'rating',
				label: 'Rating',
				value: '+ Add yours',
				control: 'add',
				chip: null,
			});
			expect(table.cells[1]).toMatchObject({ key: 'weight', control: 'change', chip: null });
			expect(table.addYours).toBe(false);
		}
	);

	it('is the one line with Add yours when none of the four values exists', { tags: ['192UC18'] }, () => {
		const table = yoursOf(ownerGame({}));

		expect(table.cells).toEqual([]);
		expect(table.addYours).toBe(true);
	});

	it(
		'opens the rating, weight and age cells with + Add yours and no line when the table is opened',
		{ tags: ['192UC18'] },
		() => {
			const table = yoursTable(ownerGame({}), { open: true });

			expect(table.cells.map(({ key, value, control }) => ({ key, value, control }))).toEqual([
				{ key: 'rating', value: '+ Add yours', control: 'add' },
				{ key: 'weight', value: '+ Add yours', control: 'add' },
				{ key: 'age', value: '+ Add yours', control: 'add' },
			]);
			expect(table.emptyText).toBeNull();
			expect(table.addYours).toBe(false);
		}
	);

	it('passes the opened state from the page model to the table', { tags: ['192UC18'] }, () => {
		const model = modelOf(ownerGame({}), { yoursOpen: true });

		expect(model.yoursTable.cells).toHaveLength(3);
	});
});

describe('value send callouts and chips', () => {
	const ownerGame = (overrides) =>
		bggGame({ ownerRating: null, ownerWeightVote: null, ownerBestPlayerCounts: [], ownerAgeVote: null, ...overrides });
	const yoursOf = (game) => modelOf(game).yoursTable;

	it('shows a pending weight vote with its level and a Pending chip', { tags: ['194UC11'] }, () => {
		const cell = yoursOf(ownerGame({ ownerWeightVote: 3, ownerWeightStatus: 'pending' })).cells[1];

		expect(cell).toEqual({
			key: 'weight',
			label: 'Weight',
			value: '3 · Adept',
			control: 'change',
			chip: { key: 'pending', word: 'Pending' },
		});
	});

	it('shows a failed weight vote with its level and a Failed chip', { tags: ['194UC11'] }, () => {
		const cell = yoursOf(ownerGame({ ownerWeightVote: 3, ownerWeightStatus: 'failed' })).cells[1];

		expect(cell).toMatchObject({ value: '3 · Adept', control: 'change', chip: { key: 'failed', word: 'Failed' } });
	});

	it('shows a cleared weight vote as Cleared with its chip and no control', { tags: ['194UC11'] }, () => {
		const pending = yoursOf(ownerGame({ ownerWeightStatus: 'pending' })).cells[1];
		const failed = yoursOf(ownerGame({ ownerWeightStatus: 'failed' })).cells[1];

		expect(pending).toEqual({
			key: 'weight',
			label: 'Weight',
			value: 'Cleared',
			control: null,
			chip: { key: 'pending', word: 'Pending' },
		});
		expect(failed).toMatchObject({ value: 'Cleared', control: null, chip: { key: 'failed', word: 'Failed' } });
	});

	it('offers + Add yours for a missing weight vote beside a rating', { tags: ['194UC12'] }, () => {
		const table = yoursOf(ownerGame({ ownerRating: 8 }));

		expect(table.cells[1]).toEqual({
			key: 'weight',
			label: 'Weight',
			value: '+ Add yours',
			control: 'add',
			chip: null,
		});
	});

	it(
		'offers + Add yours for the rating, the weight vote and the age vote when the table is opened',
		{ tags: ['194UC12'] },
		() => {
			const table = yoursTable(ownerGame({}), { open: true });

			expect(table.cells.map(({ key, control }) => ({ key, control }))).toEqual([
				{ key: 'rating', control: 'add' },
				{ key: 'weight', control: 'add' },
				{ key: 'age', control: 'add' },
			]);
		}
	);

	it('keeps the table for a pending clear of another value', { tags: ['194UC12'] }, () => {
		const table = yoursOf(ownerGame({ ownerWeightStatus: 'pending' }));

		expect(table.cells.map(({ key, value }) => ({ key, value }))).toEqual([
			{ key: 'rating', value: '+ Add yours' },
			{ key: 'weight', value: 'Cleared' },
			{ key: 'age', value: '+ Add yours' },
		]);
	});

	it('shows a pending age vote with its age and a Pending chip', { tags: ['195UC11'] }, () => {
		const cell = yoursOf(ownerGame({ ownerAgeVote: 10, ownerAgeStatus: 'pending' })).cells.find(
			({ key }) => key === 'age'
		);

		expect(cell).toEqual({
			key: 'age',
			label: 'Age',
			value: '10 and up',
			control: 'change',
			chip: { key: 'pending', word: 'Pending' },
		});
	});

	it('shows a failed age vote with its age and a Failed chip', { tags: ['195UC11'] }, () => {
		const cell = yoursOf(ownerGame({ ownerAgeVote: 10, ownerAgeStatus: 'failed' })).cells.find(
			({ key }) => key === 'age'
		);

		expect(cell).toMatchObject({ value: '10 and up', control: 'change', chip: { key: 'failed', word: 'Failed' } });
	});

	it('shows a cleared age vote as Cleared with its chip and no control', { tags: ['195UC11'] }, () => {
		const pending = yoursOf(ownerGame({ ownerAgeStatus: 'pending' })).cells.find(({ key }) => key === 'age');
		const failed = yoursOf(ownerGame({ ownerAgeStatus: 'failed' })).cells.find(({ key }) => key === 'age');

		expect(pending).toEqual({
			key: 'age',
			label: 'Age',
			value: 'Cleared',
			control: null,
			chip: { key: 'pending', word: 'Pending' },
		});
		expect(failed).toMatchObject({ value: 'Cleared', control: null, chip: { key: 'failed', word: 'Failed' } });
	});

	it('shows a stored age vote with a Change control and no chip', { tags: ['195UC11'] }, () => {
		const cell = yoursOf(ownerGame({ ownerAgeVote: 21 })).cells.find(({ key }) => key === 'age');

		expect(cell).toEqual({ key: 'age', label: 'Age', value: '21 and up', control: 'change', chip: null });
	});

	it('offers + Add yours for a missing age vote beside a rating', { tags: ['195UC12'] }, () => {
		const cell = yoursOf(ownerGame({ ownerRating: 8 })).cells.find(({ key }) => key === 'age');

		expect(cell).toEqual({ key: 'age', label: 'Age', value: '+ Add yours', control: 'add', chip: null });
	});

	it('offers no table for a hand-added game with an age vote field', { tags: ['195UC12'] }, () => {
		expect(yoursTable({ ...ownerGame({ ownerAgeVote: 10 }), bggId: null })).toBeNull();
	});

	it('words the cancel refused because BGG already has part of an age clear', { tags: ['195UC5'] }, () => {
		const refused = new Error('{"reason":"age-clear-reached-bgg"}');

		expect(sendErrorText('cancel', refused)).toBe(
			'The change was not cancelled. BGG already has part of it, so it will be sent again by itself.'
		);
	});

	it.each([
		['cancel', new Error('{"reason":"nothing-to-send"}')],
		['cancel', new Error('Failed to fetch')],
		['cancel', undefined],
		['retry', new Error('{"reason":"age-clear-reached-bgg"}')],
	])('keeps the generic text of a %s that fails for another reason', { tags: ['195UC5'] }, (kind, error) => {
		expect(sendErrorText(kind, error)).toBe(
			`The change was not ${kind === 'retry' ? 'retried' : 'cancelled'}. Check that the app is running, then try again.`
		);
	});

	it('words the error of a failed weight vote save and clear', { tags: ['194UC11'] }, () => {
		expect(valueErrorText('weight', false)).toBe(
			'The weight vote was not saved. Check that the app is running, then try again.'
		);
		expect(valueErrorText('weight', true)).toBe(
			'The weight vote was not cleared. Check that the app is running, then try again.'
		);
		expect(valueErrorText('rating', false)).toBe(
			'The rating was not saved. Check that the app is running, then try again.'
		);
	});

	it('shows a failed rating with its value, a Change control and a Failed chip', { tags: ['193UC13'] }, () => {
		const cell = yoursOf(ownerGame({ ownerRating: 8, ownerRatingStatus: 'failed' })).cells[0];

		expect(cell).toEqual({
			key: 'rating',
			label: 'Rating',
			value: '8.0',
			control: 'change',
			chip: { key: 'failed', word: 'Failed' },
		});
	});

	it('shows a failed clear as Cleared with a Failed chip', { tags: ['193UC13'] }, () => {
		const cell = yoursOf(ownerGame({ ownerRating: null, ownerRatingStatus: 'failed' })).cells[0];

		expect(cell).toMatchObject({ value: 'Cleared', control: null, chip: { key: 'failed', word: 'Failed' } });
	});

	it(
		'puts the failed value callout first and the add callouts before the waiting callout',
		{ tags: ['193UC11'] },
		() => {
			const failedValue = modelOf(ownerGame({ ownerRating: 8, ownerRatingStatus: 'failed' }), { bggReachable: false });
			const pendingAdd = modelOf(ownerGame({ bggStatus: 'pending', ownerRating: 8, ownerRatingStatus: 'pending' }), {
				bggReachable: false,
			});
			const failedAdd = modelOf(ownerGame({ bggStatus: 'failed', ownerRating: 8, ownerRatingStatus: 'failed' }));
			const waiting = modelOf(ownerGame({ ownerRating: 8, ownerRatingStatus: 'pending' }), { bggReachable: false });

			expect(failedValue.callout.kind).toBe('failed');
			expect(failedValue.callout.actions).toEqual(['retry', 'cancel']);
			expect(pendingAdd.callout.text).toContain('Waiting to be sent to BGG.');
			expect(failedAdd.callout).toEqual({ kind: 'failed' });
			expect(waiting.callout.text).toContain('1 change waits');
		}
	);

	it('shows the waiting callout when the jobs service saw BGG unavailable', { tags: ['193UC12'] }, () => {
		const model = modelOf(ownerGame({ ownerRating: 8, ownerRatingStatus: 'pending', ownerRatingWaitsForBgg: true }));

		expect(model.callout.kind).toBe('pending');
	});
});
