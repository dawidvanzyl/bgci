import { defineConfig } from 'vitest/config';

export default defineConfig({
	test: {
		environment: 'node',
		include: ['tests/**/*.test.js'],
		// Every UC code a frontend test uses is registered here: name is the code, description is the
		// behaviour it proves. A test that uses an unregistered tag fails the run.
		tags: [
			{ name: '55UC1', description: 'Sync request sends POST to the sync endpoint and resolves' },
			{ name: '55UC2', description: 'Sync request rejects with the response text on a server error' },
			{ name: '111UC17', description: 'The BGG badge shows the right sentence, glyph and word for each status' },
			{ name: '111UC18', description: 'A game added by hand has no BGG badge and no status' },
			{ name: '111UC19', description: 'An add resolves to the id and status, and a remove resolves with no value' },
			{
				name: '112UC7',
				description: 'A refused add from BGG becomes a refusal error with the game name and the exact message',
			},
			{ name: '141UC8', description: 'A queued or running sync status counts as not finished' },
			{ name: '143UC6', description: 'A rating count formats in full, with k or with M' },
			{ name: '143UC7', description: 'The count text reads one rating or the formatted count of ratings' },
			{ name: '143UC8', description: 'A last-changed date reads as a relative date' },
			{ name: '143UC9', description: 'The info hero line holds the count and the refresh date, the count, or nothing' },
			{ name: '144UC6', description: 'A rating that rose or fell gets a better or worse change mark' },
			{ name: '144UC7', description: 'A rank number that went down or up gets a better or worse change mark' },
			{ name: '144UC8', description: 'No change mark shows for the same value, the first snapshot or the first rank' },
			{ name: '144UC9', description: 'A snapshot formats as date, decimals, rating count and rank' },
			{ name: '144UC10', description: 'The history view picks the charts, the first rows and the Show all label' },
			{ name: '144UC11', description: 'The rank chart has rank 1 at the top' },
			{ name: '145UC6', description: 'The status text names the result and time of the last membership sync' },
			{ name: '145UC7', description: 'The header icon is amber, blue or absent by the last runs' },
			{ name: '145UC8', description: 'A time of day reads as a relative time, past or future' },
			{ name: '145UC9', description: 'The newest 5 errors show with a Show all label when there are more' },
			{ name: '145UC10', description: 'An error names its job and marks a manual sync' },
			{ name: '155UC1', description: 'One module holds the five weight levels for the cards and the game page' },
			{ name: '155UC2', description: 'The level lookup returns the right level at each bound and above 5' },
			{ name: '155UC3', description: 'The weight tooltip text uses two decimals and the level range' },
			{ name: '155UC4', description: 'The expansion rating badge text matches the list format with or without count' },
			{ name: '164UC1', description: 'An expansion summary counts, dots and rolls up the problems of a family' },
			{ name: '164UC2', description: 'Expansions group under their base game with shown and total, orphans last' },
			{ name: '164UC3', description: 'A filter only an expansion matches opens its family and counts a match' },
			{ name: '164UC4', description: 'The cover flag is failed, pending, old values, by hand or none, in that order' },
			{ name: '164UC5', description: 'A BGG game is old when the refresh could not read it or missed its slot' },
			{ name: '164UC6', description: 'A game matches only when it meets every active filter' },
			{ name: '164UC7', description: 'Each active filter is counted and has a chip that removes only that filter' },
			{ name: '164UC8', description: 'The shelf count covers base games, orphan expansions and matching expansions' },
			{
				name: '166UC1',
				description: 'A row whose values span less than its smallest span uses the smallest span centred on the values',
			},
			{ name: '166UC2', description: 'The nearest snapshot is the one whose time is closest to the pointer' },
		],
	},
});
