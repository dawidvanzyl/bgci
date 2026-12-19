/** A write that mock BGG accepted. The username comes from the login of the session. */
export interface BggWrite {
	action: 'add' | 'remove' | 'rating' | 'weight' | 'age';
	username: string;
	bggId?: number;
	collId: number | null;
	/** The level of a weight write, 1 to 5, or `clear`. */
	level?: number | 'clear';
	/** The minimum age an age write set. */
	minAge?: number;
	/** The maximum age an age write set. */
	maxAge?: number;
	/** True when an age write cleared the age vote, which removes both ages. */
	clear?: boolean;
	/** The rating of a rating write, as the request sent it. */
	rating?: number | string | null;
	/** True when the rating request still held the comment and the status of the item. */
	keptFields?: boolean;
}

/** One add or remove that reached mock BGG, accepted or not. The times are milliseconds since the epoch. */
export interface BggAttempt {
	action: 'add' | 'remove' | 'rating' | 'weight' | 'age';
	/** The minimum age an age attempt sets. */
	minAge?: number;
	/** The maximum age an age attempt sets. */
	maxAge?: number;
	/** True when an age attempt clears the age vote. */
	clear?: boolean;
	/** The level of a weight attempt, 1 to 5, or `clear`. */
	level?: number | 'clear';
	/** The rating of a rating attempt, as the request sent it. */
	rating?: number | string | null;
	/** Null when the session was not valid. */
	username: string | null;
	bggId?: number;
	/** Known for an add once it is accepted; always known for a remove. */
	collId: number | null;
	/** Null while the write is held. */
	outcome: 'accepted' | 'failed' | 'rejected' | null;
	startedAt: number;
	/** Null while the write is held. */
	endedAt: number | null;
}

/** One full read of the collection, not the item lookup. The time is in the clock of the attempts. */
export interface BggCollectionRead {
	subtype: 'boardgame' | 'boardgameexpansion';
	at: number;
}

export interface BggReport {
	attempts: BggAttempt[];
	maxConcurrentWrites: number;
	writes: BggWrite[];
	acceptedLogins: number;
	rejectedLogins: number;
	rejectedWrites: number;
	/** Every full collection read that mock BGG answered, in order. */
	collectionReads: BggCollectionRead[];
}

export interface MockCollectionItem {
	bggId: number;
	collId: number;
	name: string;
	year?: number;
	expansion?: boolean;
}

export interface BggThing {
	id: number;
	name: string;
	year: number;
	minPlayers: number;
	maxPlayers: number;
	playTime: number;
	minPlayTime: number;
	maxPlayTime: number;
	minAge: number;
	rating: number;
	weight: number;
}

/** The values of a game that mock BGG can change. A given key replaces the data-set value. */
export interface BggGameMetrics {
	rating?: number;
	ratingCount?: number;
	rank?: number;
	weight?: number;
	year?: number;
	minPlayers?: number;
	maxPlayers?: number;
	/** The BGG row labels that the player count poll rates best, such as "4" or "8+". An empty list means no votes. */
	bestPlayerCounts?: string[];
	/** The age that the player age poll rates highest. `null` means no votes. */
	communityAge?: number | null;
	bestPlayerCountMin?: number;
	bestPlayerCountMax?: number;
	playTime?: number;
	minPlayTime?: number;
	maxPlayTime?: number;
	minAge?: number;
	description?: string;
	categories?: string[];
	mechanics?: string[];
}

/** The answer of the owner on the player count poll. Only `best` counts as a Best player count. */
export type PlayerCountVote = 'best' | 'recommended' | 'notRecommended';

/** The owner values that mock BGG serves to a signed-in read. A given key replaces the earlier value. */
export interface BggOwnerValues {
	/** The owner rating. `null` clears it. */
	rating?: number | null;
	/** The weight vote, 1 to 5. `null` clears it. */
	weightVote?: number | null;
	/** The player count answers by row label, such as `'4'`. They replace the earlier answers. */
	playerCountVotes?: Record<string, PlayerCountVote>;
	/** The minimum age answer. `null` clears it. It is one of the twelve BGG ages. */
	minAge?: number | null;
	/** The maximum age answer. `null` clears it. It is never the age of the owner. */
	maxAge?: number | null;
}

export interface BggSearchItem {
	id: number;
	name: string;
}

const unescapeXml = (value: string): string =>
	value
		.replace(/&quot;/g, '"')
		.replace(/&lt;/g, '<')
		.replace(/&gt;/g, '>')
		.replace(/&amp;/g, '&');

const items = (xml: string): string[] => xml.match(/<item\b[\s\S]*?<\/item>/g) ?? [];

/** Reads the `value` attribute of the first element with the tag, or the named attribute when given. */
const attribute = (xml: string, tag: string, name = 'value'): string => {
	const match = new RegExp(`<${tag}\\b[^>]*?\\b${name}="([^"]*)"`).exec(xml);
	if (!match) {
		throw new Error(`BGG XML has no ${tag} ${name}`);
	}
	return unescapeXml(match[1]);
};

const primaryName = (xml: string): string => {
	const match = /<name\b[^>]*?\btype="primary"[^>]*?\bvalue="([^"]*)"/.exec(xml);
	if (!match) {
		throw new Error('BGG XML has no primary name');
	}
	return unescapeXml(match[1]);
};

/** Client for the control endpoints of the mock BGG server (e2e/mock-bgg/server.mjs). */
export class MockBgg {
	constructor(private readonly baseUrl: string) {}

	async reset(): Promise<void> {
		await this.post('/__control/reset', {});
	}

	async setAvailable(available: boolean): Promise<void> {
		await this.post('/__control/availability', { available });
	}

	/**
	 * While rejected, every login gets a 400 and every add and remove gets a 401, whatever session it carries.
	 * `reset()` turns it off.
	 */
	async setLoginsRejected(rejected: boolean): Promise<void> {
		await this.post('/__control/reject-logins', { rejected });
	}

	/** Expires every session issued so far. The next add or remove with one gets a 401. A new login works. */
	async expireSessions(): Promise<void> {
		await this.post('/__control/expire-sessions', {});
	}

	/**
	 * `all`: every write with a valid session waits until `releaseWrites()`.
	 * `next`: only the next such write waits.
	 */
	async holdWrites(mode: 'all' | 'next'): Promise<void> {
		await this.post('/__control/hold-writes', { mode });
	}

	/**
	 * Answers every held write as it would have been answered without the hold, and turns the hold off.
	 * With `keepHold`, the hold stays on, so the next write waits too. Use it in place of a release and a new hold:
	 * a write that comes between those two calls is not held.
	 */
	async releaseWrites(options: { keepHold?: boolean } = {}): Promise<void> {
		await this.post('/__control/release-writes', { keepHold: options.keepHold ?? false });
	}

	/** The next `count` writes with a valid session answer 500 and change nothing. */
	async failNextWrites(count: number): Promise<void> {
		await this.post('/__control/fail-next-writes', { count });
	}

	/**
	 * Each of the next `count` writes with a valid session does its work, as an accepted write does, and then answers 500.
	 * Its attempt has the outcome `failed`. `reset()` sets the count to 0.
	 */
	async applyButFailNextWrites(count: number): Promise<void> {
		await this.post('/__control/apply-fail-next-writes', { count });
	}

	/** While enabled, the BGG search also returns the expansions whose name matches. `reset()` enables it. */
	async setSearchIncludesExpansions(enabled: boolean): Promise<void> {
		await this.post('/__control/search-expansions', { enabled });
	}

	/**
	 * While the offset is not 0, the collection item lookup by BGG id answers each item with its collection item id
	 * plus the offset, so a remove that uses the looked-up id and not the stored one is seen. `reset()` sets 0.
	 */
	async setLookupCollIdOffset(offset: number): Promise<void> {
		await this.post('/__control/lookup-coll-id-offset', { offset });
	}

	/** While disabled, the collection item lookup answers an empty collection. `reset()` enables it. */
	async setCollectionLookup(enabled: boolean): Promise<void> {
		await this.post('/__control/collection-lookup', { enabled });
	}

	/**
	 * While enabled, every full collection read answers HTTP 200 with a body that is not XML, so BGG is up but its
	 * answer cannot be read. The collection item lookup still works. `reset()` disables it.
	 */
	async setCollectionReadError(enabled: boolean): Promise<void> {
		await this.post('/__control/collection-read-error', { enabled });
	}

	async setCollection(items: MockCollectionItem[]): Promise<void> {
		await this.post('/__control/collection', { items });
	}

	/** Every later `thing` answer serves these values for the game. `reset()` restores the data-set values. */
	async setGameMetrics(bggId: number, metrics: BggGameMetrics): Promise<void> {
		await this.post('/__control/game-metrics', { bggId, metrics });
	}

	/**
	 * Every later signed-in read of the owner values serves these values for the game. The reads are the collection
	 * item, the poll view and the poll results. `reset()` clears them.
	 */
	async setOwnerValues(bggId: number, values: BggOwnerValues): Promise<void> {
		await this.post('/__control/owner-values', { bggId, values });
	}

	/**
	 * While enabled, the poll view and the poll results answer HTTP 200 with an HTML page, as BGG does without a
	 * login. The collection item read is not affected. `reset()` disables it.
	 */
	async setSignedOutVotes(enabled: boolean): Promise<void> {
		await this.post('/__control/signed-out-votes', { enabled });
	}

	/**
	 * While on, the two vote POSTs answer HTTP 200 with the login page and change nothing, and each is recorded as a
	 * rejected `weight` attempt. The poll view, the results read and the login stay signed in. `reset()` turns it off.
	 */
	async setSignedOutVotePosts(on: boolean): Promise<void> {
		await this.post('/__control/signed-out-vote-posts', { on });
	}

	/** Every later `thing` answer leaves the game out. `reset()` clears it. */
	async omitFromThing(bggId: number): Promise<void> {
		await this.post('/__control/omit-from-thing', { bggId });
	}

	async report(): Promise<BggReport> {
		const response = await fetch(`${this.baseUrl}/__control/calls`);
		return (await response.json()) as BggReport;
	}

	/** The write attempts of the given kind that have started, in start order. */
	async attempts(
		action: 'add' | 'remove' | 'rating' | 'weight' | 'age',
		predicate: (attempt: BggAttempt) => boolean = () => true
	): Promise<BggAttempt[]> {
		return (await this.report()).attempts.filter((attempt) => attempt.action === action && predicate(attempt));
	}

	/** The adds and removes that mock BGG accepted, in order. */
	async acceptedWrites(): Promise<BggWrite[]> {
		return (await this.report()).writes;
	}

	/** The rating writes that mock BGG accepted for the game, in order. */
	async ratingWrites(bggId: number): Promise<BggWrite[]> {
		return (await this.acceptedWrites()).filter((write) => write.action === 'rating' && write.bggId === bggId);
	}

	/** The weight writes that mock BGG accepted for the game, in order, with their level or `clear`. */
	async weightWrites(bggId: number): Promise<BggWrite[]> {
		return (await this.acceptedWrites()).filter((write) => write.action === 'weight' && write.bggId === bggId);
	}

	/** The age writes that mock BGG accepted for the game, in order, with what each set or cleared. */
	async ageWrites(bggId: number): Promise<BggWrite[]> {
		return (await this.acceptedWrites()).filter((write) => write.action === 'age' && write.bggId === bggId);
	}

	/** The owner values that mock BGG holds for the game now. A value that was never set or was cleared is absent or null. */
	async ownerValues(bggId: number): Promise<BggOwnerValues> {
		const response = await fetch(`${this.baseUrl}/__control/owner-values?bggId=${bggId}`);
		if (!response.ok) {
			throw new Error(`Mock BGG owner-values returned ${response.status}`);
		}
		return (await response.json()) as BggOwnerValues;
	}

	/** Calls the BGG thing endpoint and returns every item in the response. */
	async thing(id: number): Promise<BggThing[]> {
		const xml = await this.getXml(`/xmlapi2/thing?id=${id}`);
		return items(xml).map((item) => ({
			id: Number(attribute(item, 'item', 'id')),
			name: primaryName(item),
			year: Number(attribute(item, 'yearpublished')),
			minPlayers: Number(attribute(item, 'minplayers')),
			maxPlayers: Number(attribute(item, 'maxplayers')),
			playTime: Number(attribute(item, 'playingtime')),
			minPlayTime: Number(attribute(item, 'minplaytime')),
			maxPlayTime: Number(attribute(item, 'maxplaytime')),
			minAge: Number(attribute(item, 'minage')),
			rating: Number(attribute(item, 'average')),
			weight: Number(attribute(item, 'averageweight')),
		}));
	}

	/** Calls the BGG search endpoint and returns every item in the response. */
	async search(query: string): Promise<BggSearchItem[]> {
		const xml = await this.getXml(`/xmlapi2/search?query=${encodeURIComponent(query)}`);
		return items(xml).map((item) => ({
			id: Number(attribute(item, 'item', 'id')),
			name: primaryName(item),
		}));
	}

	private async getXml(path: string): Promise<string> {
		const response = await fetch(`${this.baseUrl}${path}`);
		if (!response.ok) {
			throw new Error(`Mock BGG ${path} returned ${response.status}`);
		}
		return response.text();
	}

	private async post(path: string, body: unknown): Promise<void> {
		const response = await fetch(`${this.baseUrl}${path}`, {
			method: 'POST',
			headers: { 'Content-Type': 'application/json' },
			body: JSON.stringify(body),
		});
		if (!response.ok) {
			throw new Error(`Mock BGG ${path} returned ${response.status}`);
		}
	}
}
