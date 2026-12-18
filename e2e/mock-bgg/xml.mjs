const escapeXml = (value) =>
	String(value).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

const link = (type, value, extra = '') => `<link type="${type}" id="0" value="${escapeXml(value)}"${extra}/>`;

export function searchXml(matches) {
	const items = matches
		.map(
			(g) =>
				`<item type="boardgame" id="${g.id}"><name type="primary" value="${escapeXml(g.name)}"/>` +
				`<yearpublished value="${g.year}"/></item>`
		)
		.join('');
	return `<?xml version="1.0" encoding="utf-8"?><items total="${matches.length}">${items}</items>`;
}

/**
 * The suggested_numplayers poll that gives the best player count: the min and the max tie for the most Best votes.
 * A game without a best player count has no poll.
 */
function bestPlayerCountPoll({ bestPlayerCountMin: min, bestPlayerCountMax: max, bestPlayerCounts }) {
	if (bestPlayerCounts !== undefined) {
		return bestPlayerCountLabelsPoll(bestPlayerCounts);
	}
	if (!min) {
		return '';
	}
	const winners = max && max !== min ? [min, max] : [min];
	const highest = winners[winners.length - 1];
	const counts = Array.from({ length: highest + 1 }, (_, index) => index + 1);
	const results = counts
		.map((count) => {
			const best = winners.includes(count) ? 20 : 2;
			return (
				`<results numplayers="${count}"><result value="Best" numvotes="${best}"/>` +
				`<result value="Recommended" numvotes="5"/><result value="Not Recommended" numvotes="1"/></results>`
			);
		})
		.join('');
	const totalVotes = 26 * counts.length;
	return `<poll name="suggested_numplayers" title="User Suggested Number of Players" totalvotes="${totalVotes}">${results}</poll>`;
}

/**
 * The suggested_numplayers poll of a game with `bestPlayerCounts`, a list of BGG row labels such as "4" or "8+".
 * The rows run from 1 to the highest number, plus a "{n}+" row for a plus label. Every listed row has the most Best
 * votes and every other row fewer. An empty list gives a poll with no votes.
 */
function bestPlayerCountLabelsPoll(labels) {
	const highest = Math.max(0, ...labels.map((label) => parseInt(label, 10)));
	const plusRows = labels.filter((label) => label.endsWith('+'));
	const rows = [...Array.from({ length: highest }, (_, index) => String(index + 1)), ...plusRows];
	const hasVotes = labels.length > 0;
	const rowXml = (row) => {
		const best = hasVotes ? (labels.includes(row) ? 20 : 2) : 0;
		const other = hasVotes ? 5 : 0;
		return (
			`<results numplayers="${row}"><result value="Best" numvotes="${best}"/>` +
			`<result value="Recommended" numvotes="${other}"/><result value="Not Recommended" numvotes="0"/></results>`
		);
	};
	const resultRows = hasVotes ? rows : ['1', '2'];
	const totalVotes = hasVotes ? 26 * rows.length : 0;
	return (
		`<poll name="suggested_numplayers" title="User Suggested Number of Players" totalvotes="${totalVotes}">` +
		resultRows.map(rowXml).join('') +
		`</poll>`
	);
}

const playerAgeAnswers = ['2', '3', '4', '5', '6', '8', '10', '12', '14', '16', '18', '21 and up'];

/**
 * The suggested_playerage poll of a game with `communityAge`. A number gives that answer the most votes and every
 * other answer fewer. `null` gives a poll with no votes. A game without the key has no poll.
 */
function playerAgePoll({ communityAge }) {
	if (communityAge === undefined) {
		return '';
	}
	const results = playerAgeAnswers
		.map((answer) => {
			const votes = communityAge === null ? 0 : parseInt(answer, 10) === communityAge ? 20 : 2;
			return `<result value="${answer}" numvotes="${votes}"/>`;
		})
		.join('');
	const totalVotes = communityAge === null ? 0 : 20 + 2 * (playerAgeAnswers.length - 1);
	return `<poll name="suggested_playerage" title="User Suggested Player Age" totalvotes="${totalVotes}"><results>${results}</results></poll>`;
}

/** The rating statistics. A game without a rating count has no `usersrated`, and one without a rank is Not Ranked. */
function ratingStatistics({ rating, ratingCount, rank, weight }) {
	const usersRated = ratingCount === undefined ? '' : `<usersrated value="${ratingCount}"/>`;
	return (
		`<statistics><ratings>${usersRated}<average value="${rating}"/>` +
		`<ranks><rank type="subtype" id="1" name="boardgame" value="${rank ?? 'Not Ranked'}"/></ranks>` +
		`<averageweight value="${weight}"/></ratings></statistics>`
	);
}

export function thingXml(games, imageBaseUrl) {
	const items = games.map((game) => thingItemXml(game, imageBaseUrl)).join('');
	return `<?xml version="1.0" encoding="utf-8"?><items>${items}</items>`;
}

function thingItemXml(game, imageBaseUrl) {
	const links = [
		...game.categories.map((c) => link('boardgamecategory', c)),
		...game.mechanics.map((m) => link('boardgamemechanic', m)),
		...game.designers.map((d) => link('boardgamedesigner', d)),
		...game.artists.map((a) => link('boardgameartist', a)),
		...game.publishers.map((p) => link('boardgamepublisher', p)),
		...game.subdomains.map((s) => link('boardgamesubdomain', s)),
		...game.expansions.map((e) => `<link type="boardgameexpansion" id="${e.id}" value="${escapeXml(e.name)}"/>`),
		...(game.expansionOf
			? [`<link type="boardgameexpansion" id="${game.expansionOf}" value="Parent" inbound="true"/>`]
			: []),
	].join('');

	return (
		`<item type="${game.type}" id="${game.id}">` +
		`<thumbnail>${imageBaseUrl}/images/${game.id}.svg</thumbnail>` +
		`<image>${imageBaseUrl}/images/${game.id}.svg</image>` +
		`<name type="primary" sortindex="1" value="${escapeXml(game.name)}"/>` +
		`<description>${escapeXml(game.description)}</description>` +
		`<yearpublished value="${game.year}"/>` +
		`<minplayers value="${game.minPlayers}"/><maxplayers value="${game.maxPlayers}"/>` +
		`<playingtime value="${game.playTime}"/><minplaytime value="${game.minPlayTime}"/>` +
		`<maxplaytime value="${game.maxPlayTime}"/><minage value="${game.minAge}"/>` +
		bestPlayerCountPoll(game) +
		playerAgePoll(game) +
		links +
		ratingStatistics(game) +
		`</item>`
	);
}

export function collectionXml(items) {
	const body = items
		.map(
			(i) =>
				`<item objecttype="thing" objectid="${i.bggId}" collid="${i.collId}">` +
				`<name sortindex="1">${escapeXml(i.name)}</name>` +
				`<yearpublished>${i.year ?? ''}</yearpublished>` +
				`<status own="1"/></item>`
		)
		.join('');
	return `<?xml version="1.0" encoding="utf-8"?><items totalitems="${items.length}">${body}</items>`;
}

export const emptyItemsXml = '<?xml version="1.0" encoding="utf-8"?><items total="0"></items>';
