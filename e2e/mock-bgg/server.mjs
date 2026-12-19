// Mock of BoardGameGeek for the QA stack: the XML API 2, the login and the collection write calls.
// It has no dependencies. Tests steer it through the /__control endpoints.
import { readFileSync } from 'node:fs';
import { randomUUID } from 'node:crypto';
import { createServer } from 'node:http';
import { collectionXml, emptyItemsXml, searchXml, thingXml } from './xml.mjs';

const { games } = JSON.parse(readFileSync(new URL('../../test-data/bgg-games.json', import.meta.url), 'utf8'));

const validateGames = () => {
	const ids = new Set();
	for (const game of games) {
		if (ids.has(game.id)) {
			throw new Error(`Duplicate game id ${game.id} in the game data set`);
		}
		ids.add(game.id);
	}
	for (const game of games) {
		if (game.expansionOf !== undefined && !ids.has(game.expansionOf)) {
			throw new Error(`Game ${game.id} is an expansion of ${game.expansionOf}, which is not in the game data set`);
		}
	}
};
validateGames();

const PORT = Number(process.env.PORT ?? 4010);
const PUBLIC_BASE_URL = process.env.PUBLIC_BASE_URL ?? `http://localhost:${PORT}`;

const initialState = () => ({
	available: true,
	collection: [],
	addedItems: [],
	writes: [],
	acceptedLogins: 0,
	rejectedLogins: 0,
	rejectedWrites: 0,
	loginsRejected: false,
	nextCollId: 1000,
	collectionLookupEnabled: true,
	holdMode: 'none',
	held: [],
	failWrites: 0,
	applyFailWrites: 0,
	removedCollIds: [],
	searchExpansions: true,
	lookupCollIdOffset: 0,
	attempts: [],
	activeWrites: 0,
	maxConcurrentWrites: 0,
	collectionReads: [],
	gameMetrics: new Map(),
	omittedFromThing: new Set(),
	collectionReadError: false,
	ownerValues: new Map(),
	signedOutVotes: false,
	signedOutVotePosts: false,
});

let state = initialState();

// Sessions outlive reset(), as they would on BGG. Only the expire control ends them.
const sessions = new Map();

// The most ids that one thing call may ask for, as on BGG.
const maxThingIds = 20;

// The values of a data-set entry that the metrics control may replace.
const metricKeys = [
	'rating',
	'ratingCount',
	'rank',
	'weight',
	'year',
	'minPlayers',
	'maxPlayers',
	'bestPlayerCounts',
	'communityAge',
	'bestPlayerCountMin',
	'bestPlayerCountMax',
	'playTime',
	'minPlayTime',
	'maxPlayTime',
	'minAge',
	'description',
	'categories',
	'mechanics',
];

const itemType = (game) => (game.expansionOf ? 'boardgameexpansion' : 'boardgame');

const handleThing = (url, res) => {
	const ids = (url.searchParams.get('id') ?? '').split(',').filter(Boolean);
	if (ids.length > maxThingIds) {
		return send(res, 400, `Cannot load more than ${maxThingIds} items`, 'text/plain');
	}
	// Without a type, BGG answers every item. With one, it leaves out the items of other types.
	const types = url.searchParams.get('type')?.split(',');
	const found = ids
		.map((id) => games.find((g) => String(g.id) === id))
		.filter((g) => g && !state.omittedFromThing.has(g.id) && (!types || types.includes(itemType(g))))
		.map((g) => ({ ...g, ...state.gameMetrics.get(g.id), type: itemType(g) }));
	return send(res, 200, found.length > 0 ? thingXml(found, PUBLIC_BASE_URL) : emptyItemsXml, 'application/xml');
};

const placeholderSvg = (label) =>
	`<svg xmlns="http://www.w3.org/2000/svg" width="200" height="200"><rect width="200" height="200" fill="#22263a"/>` +
	`<text x="100" y="108" fill="#e4e6f0" font-size="20" text-anchor="middle">${label}</text></svg>`;

const send = (res, status, body, contentType = 'application/json') => {
	res.writeHead(status, { 'Content-Type': contentType });
	res.end(typeof body === 'string' ? body : JSON.stringify(body));
};

const readJson = async (req) => {
	const chunks = [];
	for await (const chunk of req) {
		chunks.push(chunk);
	}
	const raw = Buffer.concat(chunks).toString('utf8');
	return raw ? JSON.parse(raw) : {};
};

const handleXmlApi = (url, res) => {
	if (!state.available) {
		return send(res, 503, 'BGG unavailable', 'text/plain');
	}

	const xml = 'application/xml';
	const endpoint = url.pathname.replace('/xmlapi2/', '');

	if (endpoint === 'search') {
		const query = (url.searchParams.get('query') ?? '').toLowerCase();
		const matches = games.filter(
			(g) => (state.searchExpansions || !g.expansionOf) && g.name.toLowerCase().includes(query)
		);
		return send(res, 200, searchXml(matches), xml);
	}

	if (endpoint === 'thing') {
		return handleThing(url, res);
	}

	if (endpoint === 'collection') {
		const bggId = url.searchParams.get('id');
		if (bggId !== null) {
			if (!state.collectionLookupEnabled) {
				return send(res, 200, collectionXml([]), xml);
			}
			const listed = [...state.addedItems, ...state.collection.filter((i) => !state.removedCollIds.includes(i.collId))];
			const found = listed
				.filter((i) => String(i.bggId) === bggId)
				.map((i) => ({ ...i, collId: i.collId + state.lookupCollIdOffset }));
			return send(res, 200, collectionXml(found), xml);
		}
		const wantsExpansions = url.searchParams.get('subtype') === 'boardgameexpansion';
		state.collectionReads.push({ subtype: wantsExpansions ? 'boardgameexpansion' : 'boardgame', at: Date.now() });
		// A 200 that is not XML. A 5xx, a 429 or no answer would read as an unavailable BGG, not as a bad answer.
		if (state.collectionReadError) {
			return send(res, 200, 'Mock BGG answered the collection read with an error', 'text/plain');
		}
		const items = state.collection.filter((i) => Boolean(i.expansion) === wantsExpansions);
		return send(res, 200, collectionXml(items), xml);
	}

	return send(res, 404, { error: `Unknown BGG endpoint: ${endpoint}` });
};

const cookieValue = (req, name) => {
	for (const pair of (req.headers.cookie ?? '').split(';')) {
		const [key, ...rest] = pair.trim().split('=');
		if (key === name) {
			return rest.join('=');
		}
	}
	return undefined;
};

/** The session of the request when mock BGG issued it, it is still valid and logins are accepted. */
const validSession = (req) => {
	const session = sessions.get(cookieValue(req, 'SessionID'));
	return !state.loginsRejected && session && session.valid ? session : undefined;
};

// The ids of the poll answers, as the reference table "Poll votes" records them.
const weightRow = 844150;
const weightColumnBase = 844144;
const minAgeRow = 68233;
const maxAgeRow = 68246;
const minAgeColumns = [68221, 68222, 68223, 68224, 68225, 68226, 68227, 68228, 68229, 68230, 68231, 68232];
const maxAgeColumns = [68234, 68235, 68236, 68237, 68238, 68239, 68240, 68241, 68242, 68243, 68244, 68245];
const ages = [2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21];
const playerRowBase = 24624;
const playerColumns = { best: 24621, recommended: 24622, notRecommended: 24623 };

const ownerKeys = ['rating', 'weightVote', 'playerCountVotes', 'minAge', 'maxAge'];

const signedOutPage = '<html><body><p>This page requires you to login.</p></body></html>';

/** A poll read has a valid session that carries the bggusername cookie, and signed-out votes are off. */
const signedInForPolls = (req) =>
	Boolean(validSession(req)) && cookieValue(req, 'bggusername') !== undefined && !state.signedOutVotes;

const playerCountRows = (game, votes) => {
	const labelled = Object.keys(votes).map(Number).filter(Number.isFinite);
	const max = Math.max(game.maxPlayers ?? 0, ...labelled);
	const rows = Array.from({ length: max }, (_, i) => ({ choiceid: playerRowBase + i + 1, choicetext: String(i + 1) }));
	rows.push({ choiceid: playerRowBase + max + 1, choicetext: `${max}+` });
	return rows;
};

const pollQuestion = (rows, answers) => ({ results: { question: { choicesr: rows }, answers } });

const pollResults = (type, game, owner) => {
	if (type === 'boardgameweight') {
		const answers = owner.weightVote
			? [{ choiceidrow: weightRow, choiceidcolumn: weightColumnBase + owner.weightVote }]
			: [];
		return { pollquestions: [pollQuestion([{ choiceid: weightRow, choicetext: 'weight' }], answers)] };
	}
	if (type === 'playerage') {
		const answers = [];
		if (owner.minAge) {
			answers.push({ choiceidrow: minAgeRow, choiceidcolumn: minAgeColumns[ages.indexOf(owner.minAge)] });
		}
		if (owner.maxAge) {
			answers.push({ choiceidrow: maxAgeRow, choiceidcolumn: maxAgeColumns[ages.indexOf(owner.maxAge)] });
		}
		const rows = [
			{ choiceid: minAgeRow, choicetext: 'minimum' },
			{ choiceid: maxAgeRow, choicetext: 'maximum' },
		];
		return { pollquestions: [pollQuestion(rows, answers)] };
	}
	const votes = owner.playerCountVotes ?? {};
	const rows = playerCountRows(game, votes);
	const answers = Object.entries(votes).map(([label, vote]) => ({
		choiceidrow: rows.find((row) => row.choicetext === label).choiceid,
		choiceidcolumn: playerColumns[vote],
	}));
	return { pollquestions: [pollQuestion(rows, answers)] };
};

/** The three signed-in reads of the owner values. They are reads: no attempt, no write, no hold, no failure. */
const handleOwnerRead = (req, url, res) => {
	if (!state.available) {
		return send(res, 503, 'BGG unavailable', 'text/plain');
	}

	if (url.pathname.startsWith('/api/collectionitem/')) {
		if (!validSession(req)) {
			return send(res, 401, { error: 'Not logged in' });
		}
		const collId = Number(url.pathname.replace('/api/collectionitem/', ''));
		const item = [...state.addedItems, ...state.collection].find((i) => i.collId === collId);
		if (!item) {
			return send(res, 404, { error: 'No such collection item' });
		}
		const rating = state.ownerValues.get(item.bggId)?.rating ?? 0;
		// A real item holds more than its rating. A PUT that sends the item back must keep these fields.
		return send(res, 200, {
			item: {
				collid: collId,
				objectid: item.bggId,
				objecttype: 'thing',
				rating,
				comment: '',
				status: { own: true },
			},
		});
	}

	if (!signedInForPolls(req)) {
		return send(res, 200, signedOutPage, 'text/html');
	}

	if (url.pathname === '/geekitempoll.php') {
		const type = url.searchParams.get('itempolltype');
		const objectId = url.searchParams.get('objectid');
		return send(res, 200, { poll: { pollid: `${type}-${objectId}` } });
	}

	const pollId = url.searchParams.get('pollid') ?? '';
	const split = pollId.lastIndexOf('-');
	const bggId = Number(pollId.slice(split + 1));
	const game = games.find((g) => g.id === bggId);
	if (!game) {
		return send(res, 404, { error: 'No such poll' });
	}
	return send(res, 200, pollResults(pollId.slice(0, split), game, state.ownerValues.get(bggId) ?? {}));
};

const handleLogin = async (req, res) => {
	const { credentials } = await readJson(req);
	if (state.loginsRejected || !credentials?.username || !credentials?.password) {
		state.rejectedLogins++;
		return send(res, 400, { error: 'Login rejected' });
	}
	const sessionId = randomUUID();
	sessions.set(sessionId, { username: credentials.username, valid: true });
	state.acceptedLogins++;
	res.writeHead(204, {
		'Set-Cookie': [
			`bggusername=${credentials.username}; Path=/`,
			'bggpassword=mock-password-cookie; Path=/',
			`SessionID=${sessionId}; Path=/`,
		],
	});
	return res.end();
};

const recordRejectedWrite = (action, bggId, collId) => {
	const now = Date.now();
	state.rejectedWrites++;
	state.attempts.push({ action, username: null, bggId, collId, outcome: 'rejected', startedAt: now, endedAt: now });
};

/**
 * Runs one write that has a valid session. It is one attempt in the report. It waits while a hold applies,
 * and then answers 500 while failures are due, or does the work. A reset answers a held write with 503.
 * The write only touches the state it started in, so a write released by a reset leaves no trace in the new state.
 */
const runWrite = async (req, res, session, attempt, work) => {
	const own = state;
	own.attempts.push(attempt);
	own.activeWrites++;
	own.maxConcurrentWrites = Math.max(own.maxConcurrentWrites, own.activeWrites);
	const finish = (outcome) => {
		attempt.outcome = outcome;
		attempt.endedAt = Date.now();
		own.activeWrites--;
	};

	const fails = own.failWrites > 0;
	if (fails) {
		own.failWrites--;
	}
	const appliesThenFails = !fails && own.applyFailWrites > 0;
	if (appliesThenFails) {
		own.applyFailWrites--;
	}

	let held = false;
	if (own.holdMode === 'all' || own.holdMode === 'next') {
		held = true;
		if (own.holdMode === 'next') {
			own.holdMode = 'none';
		}
	}
	if (held) {
		const verdict = await new Promise((resolve) => {
			own.held.push(resolve);
			res.on('close', () => resolve('gone'));
		});
		if (verdict === 'gone') {
			return finish('failed');
		}
		if (verdict === 'reset') {
			finish('failed');
			return send(res, 503, { error: 'Mock BGG was reset' });
		}
	}

	if (fails) {
		finish('failed');
		return send(res, 500, { error: 'Mock BGG failed the write' });
	}
	const body = work(own);
	if (appliesThenFails) {
		finish('failed');
		return send(res, 500, { error: 'Mock BGG applied the write and failed the answer' });
	}
	finish('accepted');
	return send(res, 200, body);
};

const handleAdd = async (req, res) => {
	const body = await readJson(req);
	const bggId = Number(body.item?.objectid);
	const session = validSession(req);
	if (!session) {
		recordRejectedWrite('add', bggId || undefined, null);
		return send(res, 401, { error: 'Not logged in' });
	}
	if (!bggId) {
		return send(res, 400, { error: 'objectid is required' });
	}
	const attempt = {
		action: 'add',
		username: session.username,
		bggId,
		collId: null,
		outcome: null,
		startedAt: Date.now(),
		endedAt: null,
	};
	return runWrite(req, res, session, attempt, (own) => {
		const collId = own.nextCollId++;
		attempt.collId = collId;
		own.addedItems.push({ bggId, collId, name: body.item.objectname ?? '' });
		own.writes.push({ action: 'add', username: session.username, bggId, collId });
		return { message: 'Item saved' };
	});
};

const handleRemove = async (req, url, res) => {
	const collId = Number(url.pathname.replace('/api/collectionitem/', ''));
	const session = validSession(req);
	if (!session) {
		recordRejectedWrite('remove', undefined, collId);
		return send(res, 401, { error: 'Not logged in' });
	}
	const attempt = {
		action: 'remove',
		username: session.username,
		collId,
		outcome: null,
		startedAt: Date.now(),
		endedAt: null,
	};
	return runWrite(req, res, session, attempt, (own) => {
		own.addedItems = own.addedItems.filter((i) => i.collId !== collId);
		own.removedCollIds.push(collId);
		own.writes.push({ action: 'remove', username: session.username, collId });
		return { message: 'Item removed from collection' };
	});
};

// The rating values that BGG reads as no rating.
const isNoRating = (rating) => rating === undefined || rating === null || rating === 0 || rating === 'N/A';

const handleRating = async (req, url, res) => {
	const collId = Number(url.pathname.replace('/api/collectionitem/', ''));
	const body = await readJson(req);
	const sent = body.item ?? {};
	const session = validSession(req);
	if (!session) {
		recordRejectedWrite('rating', undefined, collId);
		state.attempts[state.attempts.length - 1].rating = sent.rating;
		return send(res, 401, { error: 'Not logged in' });
	}
	const item = [...state.addedItems, ...state.collection].find((i) => i.collId === collId);
	if (!item) {
		return send(res, 404, { error: 'No such collection item' });
	}
	const attempt = {
		action: 'rating',
		username: session.username,
		bggId: item.bggId,
		collId,
		rating: sent.rating,
		outcome: null,
		startedAt: Date.now(),
		endedAt: null,
	};
	return runWrite(req, res, session, attempt, (own) => {
		const rating = isNoRating(sent.rating) ? null : Number(sent.rating);
		own.ownerValues.set(item.bggId, { ...own.ownerValues.get(item.bggId), rating });
		const keptFields = 'comment' in sent && sent.status?.own === true;
		own.writes.push({
			action: 'rating',
			username: session.username,
			bggId: item.bggId,
			collId,
			rating: sent.rating,
			keptFields,
		});
		return { message: 'Item updated' };
	});
};

/**
 * The age vote POST of the `playerage` poll. An answer with the key `q6930r68233` sets the minimum age, one with the key
 * `q6931r68246` sets the maximum age, and a key that is absent leaves that age as it is. A clear removes both ages. The
 * column id is stored as sent, so a bad send is seen. It is one write attempt with the action `age`, as the weight vote
 * is one with the action `weight`.
 */
const handleAgeVote = async (res, { body, pollId, bggId, session, signedIn }, req) => {
	const sent = {};
	if (body.action === 'clear') {
		sent.clear = true;
	} else {
		const ageOf = (answer, columns, row) => {
			if (typeof answer !== 'string') {
				return undefined;
			}
			const column = Number(new RegExp(`^c(\\d+)r${row}$`).exec(answer)?.[1]);
			const index = columns.indexOf(column);
			return index === -1 ? column : ages[index];
		};
		const minAge = ageOf(body[`q6930r${minAgeRow}`], minAgeColumns, minAgeRow);
		const maxAge = ageOf(body[`q6931r${maxAgeRow}`], maxAgeColumns, maxAgeRow);
		if (minAge !== undefined) {
			sent.minAge = minAge;
		}
		if (maxAge !== undefined) {
			sent.maxAge = maxAge;
		}
	}
	if (!signedIn) {
		const now = Date.now();
		state.rejectedWrites++;
		state.attempts.push({
			action: 'age',
			...sent,
			username: null,
			bggId,
			collId: null,
			outcome: 'rejected',
			startedAt: now,
			endedAt: now,
		});
		return send(res, 200, signedOutPage, 'text/html');
	}
	const attempt = {
		action: 'age',
		...sent,
		username: session.username,
		bggId,
		collId: null,
		outcome: null,
		startedAt: Date.now(),
		endedAt: null,
	};
	return runWrite(req, res, session, attempt, (own) => {
		const current = { ...own.ownerValues.get(bggId) };
		if (sent.clear) {
			current.minAge = null;
			current.maxAge = null;
		}
		if (sent.minAge !== undefined) {
			current.minAge = sent.minAge;
		}
		if (sent.maxAge !== undefined) {
			current.maxAge = sent.maxAge;
		}
		own.ownerValues.set(bggId, current);
		own.writes.push({ action: 'age', username: session.username, bggId, collId: null, ...sent });
		return { poll: { pollid: pollId } };
	});
};

/**
 * The two vote POSTs of the poll, as the reference table "Poll votes" records them. A signed-in vote is one write
 * attempt with the action `weight`. A vote with no valid session, or while signed-out vote posts or signed-out votes
 * are on, answers HTTP 200 with the login page, changes nothing and is recorded as a rejected attempt.
 */
const handleVote = async (req, res) => {
	if (!state.available) {
		return send(res, 503, 'BGG unavailable', 'text/plain');
	}
	const body = await readJson(req);
	const pollId = String(body.pollid ?? '');
	const split = pollId.lastIndexOf('-');
	const type = pollId.slice(0, split);
	const bggId = Number(pollId.slice(split + 1));
	const answer = body['q90859r' + weightRow];
	let level;
	if (body.action === 'clear') {
		level = 'clear';
	} else if (typeof answer === 'string') {
		// The column id is stored as sent, so a bad send is seen. BGG does not validate it here.
		level = Number(/^c(\d+)r/.exec(answer)?.[1]) - weightColumnBase;
	}
	const session = validSession(req);
	const signedIn = signedInForPolls(req) && !state.signedOutVotePosts;
	if (type === 'playerage') {
		return handleAgeVote(res, { body, pollId, bggId, session, signedIn }, req);
	}
	if (type !== 'boardgameweight' || level === undefined) {
		return signedIn ? send(res, 200, { poll: { pollid: pollId } }) : send(res, 200, signedOutPage, 'text/html');
	}
	if (!signedIn) {
		const now = Date.now();
		state.rejectedWrites++;
		state.attempts.push({
			action: 'weight',
			level,
			username: null,
			bggId,
			collId: null,
			outcome: 'rejected',
			startedAt: now,
			endedAt: now,
		});
		return send(res, 200, signedOutPage, 'text/html');
	}
	const attempt = {
		action: 'weight',
		level,
		username: session.username,
		bggId,
		collId: null,
		outcome: null,
		startedAt: Date.now(),
		endedAt: null,
	};
	return runWrite(req, res, session, attempt, (own) => {
		own.ownerValues.set(bggId, { ...own.ownerValues.get(bggId), weightVote: level === 'clear' ? null : level });
		own.writes.push({ action: 'weight', username: session.username, bggId, collId: null, level });
		return { poll: { pollid: pollId } };
	});
};

const handleControl = async (req, url, res) => {
	if (url.pathname === '/__control/reset') {
		const previous = state;
		state = initialState();
		for (const answer of previous.held.splice(0)) {
			answer('reset');
		}
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/availability') {
		state.available = Boolean((await readJson(req)).available);
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/reject-logins') {
		state.loginsRejected = Boolean((await readJson(req)).rejected);
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/expire-sessions') {
		for (const session of sessions.values()) {
			session.valid = false;
		}
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/collection-read-error') {
		state.collectionReadError = Boolean((await readJson(req)).enabled);
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/collection') {
		state.collection = (await readJson(req)).items ?? [];
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/hold-writes') {
		state.holdMode = (await readJson(req)).mode === 'next' ? 'next' : 'all';
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/release-writes') {
		// With keepHold, the hold stays on in the same step, so no later write can pass before a spec turns it on again.
		if (!(await readJson(req)).keepHold) {
			state.holdMode = 'none';
		}
		for (const answer of state.held.splice(0)) {
			answer('release');
		}
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/fail-next-writes') {
		state.failWrites = Number((await readJson(req)).count) || 0;
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/apply-fail-next-writes') {
		state.applyFailWrites = Number((await readJson(req)).count) || 0;
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/search-expansions') {
		state.searchExpansions = Boolean((await readJson(req)).enabled);
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/lookup-coll-id-offset') {
		state.lookupCollIdOffset = Number((await readJson(req)).offset) || 0;
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/collection-lookup') {
		state.collectionLookupEnabled = Boolean((await readJson(req)).enabled);
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/game-metrics') {
		const { bggId, metrics } = await readJson(req);
		const unknown = Object.keys(metrics ?? {}).filter((key) => !metricKeys.includes(key));
		if (!games.some((g) => g.id === bggId) || !metrics || unknown.length > 0) {
			return send(res, 400, { error: `Unknown game ${bggId} or metric: ${unknown.join(', ')}` });
		}
		state.gameMetrics.set(bggId, { ...state.gameMetrics.get(bggId), ...metrics });
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/owner-values' && req.method === 'GET') {
		const own = state.ownerValues.get(Number(url.searchParams.get('bggId'))) ?? {};
		return send(
			res,
			200,
			Object.fromEntries(ownerKeys.filter((key) => own[key] !== undefined).map((key) => [key, own[key]]))
		);
	}

	if (url.pathname === '/__control/owner-values') {
		const { bggId, values } = await readJson(req);
		const unknown = Object.keys(values ?? {}).filter((key) => !ownerKeys.includes(key));
		if (!games.some((g) => g.id === bggId) || !values || unknown.length > 0) {
			return send(res, 400, { error: `Unknown game ${bggId} or owner value: ${unknown.join(', ')}` });
		}
		state.ownerValues.set(bggId, { ...state.ownerValues.get(bggId), ...values });
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/signed-out-votes') {
		state.signedOutVotes = Boolean((await readJson(req)).enabled);
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/signed-out-vote-posts') {
		state.signedOutVotePosts = Boolean((await readJson(req)).on);
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/omit-from-thing') {
		const { bggId } = await readJson(req);
		if (!games.some((g) => g.id === bggId)) {
			return send(res, 400, { error: `Unknown game ${bggId}` });
		}
		state.omittedFromThing.add(bggId);
		return send(res, 200, {});
	}

	if (url.pathname === '/__control/calls') {
		return send(res, 200, {
			attempts: state.attempts,
			maxConcurrentWrites: state.maxConcurrentWrites,
			writes: state.writes,
			acceptedLogins: state.acceptedLogins,
			rejectedLogins: state.rejectedLogins,
			rejectedWrites: state.rejectedWrites,
			collectionReads: state.collectionReads,
		});
	}

	return send(res, 404, { error: 'Unknown control endpoint' });
};

createServer(async (req, res) => {
	try {
		const url = new URL(req.url, 'http://mock-bgg');

		if (url.pathname === '/health') {
			return send(res, 200, { status: 'ok' });
		}

		if (url.pathname.startsWith('/images/')) {
			const id = url.pathname.replace('/images/', '').replace('.svg', '');
			return send(res, 200, placeholderSvg(id), 'image/svg+xml');
		}

		if (url.pathname.startsWith('/xmlapi2/')) {
			return handleXmlApi(url, res);
		}

		if (url.pathname === '/login/api/v1' && req.method === 'POST') {
			return await handleLogin(req, res);
		}

		if (url.pathname === '/api/collectionitem' && req.method === 'POST') {
			return await handleAdd(req, res);
		}

		if (
			req.method === 'GET' &&
			(url.pathname.startsWith('/api/collectionitem/') ||
				url.pathname === '/geekitempoll.php' ||
				url.pathname === '/geekpoll.php')
		) {
			return handleOwnerRead(req, url, res);
		}

		if (req.method === 'POST' && (url.pathname === '/poll/answer' || url.pathname === '/geekpoll.php')) {
			return await handleVote(req, res);
		}

		if (url.pathname.startsWith('/api/collectionitem/') && req.method === 'DELETE') {
			return await handleRemove(req, url, res);
		}

		if (url.pathname.startsWith('/api/collectionitem/') && req.method === 'PUT') {
			return await handleRating(req, url, res);
		}

		if (url.pathname.startsWith('/__control/')) {
			return await handleControl(req, url, res);
		}

		return send(res, 404, { error: 'Not found' });
	} catch (error) {
		console.error('[mock-bgg]', error);
		return send(res, 500, { error: String(error) });
	}
}).listen(PORT, () => console.log(`[mock-bgg] listening on port ${PORT}`));
