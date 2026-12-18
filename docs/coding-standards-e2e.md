# End-to-End Test Standards

Conventions for the Playwright suite in `e2e/`.

> Workflow, branching, commit, PR and comment rules: `coding-standards.md`. Those rules
> outrank this document. Selector and wording facts come from `frontend/index.html` and
> `design-standards.md`.

---

## 1. Layout

```text
test-data/
├── bgg-games.json         # The standard game data set, shared with the live BGG write test job
└── bgg-live-test-accounts.json  # Usernames the live BGG write test may use
e2e/
├── mock-bgg/              # Mock of BGG: the XML API, the login and the collection write calls
├── playwright.config.ts
├── global-setup.ts        # Waits until the stack is up and the API sees the mock BGG
├── fixtures/              # base.ts (test + auto fixtures), mockBgg.ts (mock control client)
├── pages/                 # One page object per screen
└── features/              # Specs, one folder per feature
```

- TypeScript, ESLint and Prettier. Run `npm run lint`, `npm run format:check` and
  `npm run typecheck` from `e2e/`.
- Specs import `test` and `expect` from `fixtures/base`, never from `@playwright/test`.

## 2. Running the suite

```bash
docker compose --profile qa up --build -d
```

```bash
cd e2e && npm ci && npx playwright install chromium && npm run test:e2e
```

```bash
docker compose --profile qa down -v
```

- The stack is the `qa` profile of the root `docker-compose.yml`. It runs a PostgreSQL service with no
  volume, so every `up` starts with an empty database. Production is `docker-compose.prod.yml`.
- Ports: web UI and API (`bgci-api`) `QA_WEB_PORT` (default 15100), mock BGG `QA_MOCK_PORT` (default 15103),
  jobs dashboard `QA_JOBS_DASHBOARD_PORT` (default 15104), DbGate `QA_DBGATE_PORT` (default 15105).
- To run one story's tests, filter by its code: `npx playwright test --grep "@{IT_CODE}"`.
  Run the whole suite in CI, not locally.
- The suite shares one database, so it runs with one worker. Do not enable parallel runs.

## 3. Mock BGG

`mock-bgg` replaces BoardGameGeek. The API and the jobs service reach it through `Bgg__BaseUrl`, the site root.
The jobs service logs in with `Bgg__Username` and `Bgg__Password`. Tests never call the real BGG.

- It serves `xmlapi2/search`, `xmlapi2/thing` and `xmlapi2/collection` as BGG XML, built from the standard game data set.
  The data set is `test-data/bgg-games.json` at the repository root. Mock BGG and the live BGG write test job
  both read this one file. Neither keeps a game list of its own.
- The file is one JSON object with one key, `games`, an array of entries. An entry has these fields.
  All are required unless marked optional.

  | Field | Type | Meaning |
  |---|---|---|
  | `id` | integer | Real BGG id. Unique in the data set. |
  | `name` | string | Primary name, as mock BGG serves it. |
  | `year` | integer | Year published. |
  | `description` | string | Description text. |
  | `minPlayers`, `maxPlayers` | integer | Player count range. |
  | `playTime`, `minPlayTime`, `maxPlayTime` | integer | Minutes. |
  | `minAge` | integer | Minimum age. |
  | `rating` | number | BGG average rating. It is a community value, not a user rating. |
  | `weight` | number | BGG average weight. It is a community value, not a user weight vote. |
  | `ratingCount` | integer, optional | Number of BGG users who rated the game. Without it, mock BGG serves no `usersrated`. |
  | `rank` | integer, optional | BGG board game rank. Without it, mock BGG serves the board game rank as `Not Ranked`. |
  | `categories`, `mechanics`, `designers`, `artists`, `publishers`, `subdomains` | string[] | Link names. May be empty. |
  | `expansions` | `{ "id": integer, "name": string }[]` | Expansions of this game. May be empty. |
  | `expansionOf` | integer, optional | Only on an expansion entry: the BGG id of its parent game. |
  | `liveWritable` | boolean | `true` when the live BGG write test job may add this game to the test account and remove it again. |

- The ids are real BGG ids. The other values are test values and can differ from the current values
  on BGG. A consumer of the real BGG matches a game by `id` only, never by name or details.
- `liveWritable` applies to its own entry only. A writable parent does not make its expansions
  writable. Mark a game writable only when the test account does not own it outside the live BGG write test job.
- To add a game:
  1. Take the real BGG id from boardgamegeek.com. It must not be in the data set already.
  2. Fill every required field.
  3. For an expansion, set both sides of the link: the expansion's `expansionOf` and an entry in
     the parent's `expansions`.
  4. Set `liveWritable` to `false` unless the owner approves a live write for the game.
- To add a new kind of data, such as plays, ratings or weight votes, add a new optional key to the
  entries. Never rename or remove a key, and never give a key a new meaning. A consumer ignores keys
  it does not use. Give user-entered data its own key name, for example `plays`, `userRating` or
  `weightVote`, never `rating` or `weight`.
- The mock BGG image holds a copy of the data set made at build time. After a change to the file, run
  `docker compose --profile qa up --build -d` so the image gets it. The build reads the file through
  a second build context, so it needs Docker Compose 2.17 or later.
- It also serves the BGG write calls: the login (`login/api/v1`), the add (`api/collectionitem`) and the
  remove (`api/collectionitem/{collId}`). A login gives a session, and an add or remove needs a live session.
  An add does not change the collection that the sync reads. Only the collection item id lookup
  (a `collection` request with `id`) sees the items that adds created. That lookup also sees the items from
  `setCollection([...])`, until a remove records their collection item id.
- Read what it did with `mockBgg.report()`: the accepted writes, the accepted and rejected logins, and
  the rejected writes. `mockBgg.acceptedWrites()` returns only the accepted adds and removes, in order.
- `report().collectionReads` lists every full collection read (not the item lookup) that mock BGG answered, with
  its `subtype` and its time `at`, in the clock of `attempts`.
- `xmlapi2/thing` takes a comma-separated list of up to 20 ids and answers one item for each id it knows. 21 or more ids
  answer HTTP 400. `type=boardgame` leaves out the entries with `expansionOf`, and an expansion item has
  `type="boardgameexpansion"`. A game with a best player count has a `suggested_numplayers` poll whose `Best` winners
  give that count. A `thing` item may also carry a `suggested_playerage` poll, which the `communityAge` key sets.
- A refresh run against an unavailable mock BGG takes about 14 s for each attempt in the jobs service, because the
  BGG client retries inside the call.
- Steer it from a spec through the `mockBgg` fixture: `setAvailable(false)`,
  `setCollection([...])`, `setLoginsRejected(true)`, `expireSessions()`, `reset()`.
  `setLoginsRejected(true)` makes every login answer 400 and every add and remove answer 401.
  `expireSessions()` makes the next add or remove with an old session answer 401, while a new login works.
  `reset()` clears both controls and every control listed below.
  - `setGameMetrics(bggId, metrics)` replaces data-set values in every later `thing` answer. `metrics` may hold `rating`,
    `ratingCount`, `rank`, `weight`, `bestPlayerCountMin`, `bestPlayerCountMax`, `playTime`, `minPlayTime`, `maxPlayTime`,
    `minAge`, `description`, `categories`, `mechanics`, `year`, `minPlayers` and `maxPlayers`. `year`, `minPlayers` and
    `maxPlayers` replace `yearpublished`, `minplayers` and `maxplayers`. `bestPlayerCounts` (an array of BGG row labels
    such as `"4"` or `"8+"`) serves a `suggested_numplayers` poll in which each listed row has the most `Best` votes;
    an empty array serves a poll with no votes. `communityAge` (a number or `null`) serves a `suggested_playerage` poll in
    which that answer has the most votes; `null` serves the poll with no votes. `reset()` restores the data-set values.
  - `omitFromThing(bggId)` leaves the id out of every later `thing` answer. `reset()` clears it.
  - `setCollectionReadError(true)` makes every full collection read answer HTTP 200 with a plain text body that is not XML,
    so a membership sync fails and does not stop. `report().collectionReads` still lists the read. The item lookup does not
    change. `reset()` turns it off.
- It also holds, fails and records writes. A write is an add or a remove. Logins and the collection item lookup are not writes.
  - `holdWrites('all')` makes every write with a valid session wait until `releaseWrites()`. `holdWrites('next')` holds only the next one.
    `releaseWrites()` answers every held write as it would have been answered without the hold, and turns the hold off.
    `releaseWrites({ keepHold: true })` answers the held writes and keeps the hold on in the same step. To hold the next
    attempt, use it in place of `releaseWrites()` and then `holdWrites('all')`: a retry can start between those two calls.
    The jobs service gives up on a write after 30 seconds, so never hold a write for more than 20 seconds.
  - `failNextWrites(n)` makes the next `n` writes with a valid session answer 500 and change nothing. A write without a valid session does not use up the count.
  - `setCollectionLookup(false)` makes the collection item lookup answer an empty collection. `reset()` turns it back on.
  - `applyButFailNextWrites(n)` makes each of the next `n` writes with a valid session do its work, as an accepted write does, and then answer 500. Its attempt has the outcome `failed`. A write without a valid session does not use up the count. `reset()` sets the count to 0.
  - `setSearchIncludesExpansions(true)` makes the BGG search also return the expansions whose name matches. `reset()` turns it off.
  - `setLookupCollIdOffset(n)` makes the collection item lookup by BGG id answer each item with its collection item id plus `n`, so a remove that uses the looked-up id and not the stored one can be seen. `reset()` sets 0.
  - `report().attempts` lists every write in start order with `action`, `username`, `bggId`, `collId`, `outcome` (`accepted`, `failed` or `rejected`), `startedAt` and `endedAt`.
    `endedAt` is null while the write is held. `report().maxConcurrentWrites` is the most writes in progress at one moment since the last reset.
  - `reset()` answers every held write with 503 first.
- It also serves the rating write: `PUT api/collectionitem/{collId}` with the whole item as JSON. It needs a live session and answers 404 for an unknown item. It is a write: it has an attempt (action `rating`, with the `rating` the request sent), it can be held and it can fail on request. An accepted write answers `{"message":"Item updated"}` and sets the rating that the item read answers; a rating of `0`, `null` or `"N/A"` clears it. The report lists each accepted rating write with its `rating` and `keptFields`, which is true when the body still held the comment and the status of the item.
- It also serves the three signed-in reads of the owner values: the collection item (`GET api/collectionitem/{collId}`,
  which answers `item.rating` and 404 for an unknown item), the poll view (`GET geekitempoll.php`, which answers
  `poll.pollid`) and the poll results (`GET geekpoll.php?action=results`, which answers `pollquestions` with the answers
  of the owner and the rows). A read is not a write: it has no attempt and no hold, and it never fails on request.
  A read needs a live session and the `bggusername` cookie. The collection item read answers 401 without a session.
  A poll call without them answers HTTP 200 with an HTML page, as BGG does when signed out.
  - `setOwnerValues(bggId, values)` sets what the owner has on BGG for a game. `values` may hold `rating`, `weightVote`
    (1 to 5), `playerCountVotes` (an object of row label to `best`, `recommended` or `notRecommended`, such as
    `{ '4': 'best' }`), `minAge` and `maxAge`. A given key replaces the earlier value, and `null` clears `rating`,
    `weightVote`, `minAge` or `maxAge`. A game with no values has no rating and no votes. The last player-count row has
    the label `{max}+`. `reset()` clears every owner value.
  - `setSignedOutVotes(true)` makes the poll view and the poll results answer the HTML page for every session. The
    collection item read is not affected. `reset()` turns it off.
- The `cleanState` auto fixture empties the collection, resets the mock, resets the jobs service (`jobs.reset()`, which deletes every BGG job and waits until
  none runs) and resets the mock again, before every test. A spec never depends on data from another spec.

## 4. Writing specs

- Tag every spec with its IT code from the sub-issue: `test.describe('…', { tag: '@{IT_CODE}' }, …)`
  (see `coding-standards.md` §5). The baseline specs in `features/collection/smoke.spec.ts` carry
  `@smoke` because they predate the code workflow.
- Put selectors and page steps in a page object. A spec reads as the user story.
- Use web-first assertions (`await expect(locator).toBeVisible()`). Never use fixed sleeps. To wait
  for a side effect outside the page, use `expect.poll`.
- Wait for the UI before you interact: page objects call `goto()`, which waits for
  `body[data-ready="true"]`. `frontend/src/main.js` sets that attribute after it wires the UI.
- Prefer ids and roles that exist in `frontend/index.html`. If a control has none, add a stable
  id in the frontend rather than a brittle selector.
