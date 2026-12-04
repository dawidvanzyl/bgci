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
function bestPlayerCountPoll({ bestPlayerCountMin: min, bestPlayerCountMax: max }) {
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
