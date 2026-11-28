# BGG XML API2 findings

This file records what live calls to the BGG XML API2 showed. It sits beside `docs/bgg-xml-api2-reference.md`. The reference is not changed. A difference between the reference and a live answer is recorded here.

Each finding states how it was observed: the request, the count, the HTTP status, a short answer excerpt and the date. The owner's BGG user name appears as `{username}`. No token, password, cookie or private value appears in this file.

Observation run: 16 read-only calls with the owner's bearer token on 2026-11-28. Each call started at least 5.5 seconds after the one before. The calls were sent by a script outside the repository, which kept only the status, the time and the answer body.

## Batch size of thing

The most ids that one `thing` request accepts is 20.

- `thing?id={20 ids}&type=boardgame`: HTTP 200 (2026-11-28). The answer holds 17 items. Three of the 20 ids are expansions, and `type=boardgame` leaves them out.
- `thing?id={21 ids}&type=boardgame`: HTTP 400 with the text `Cannot load more than 20 items` (2026-11-28).
- No call with 25 ids was sent, because the call with 21 ids failed.

This matches the reference, which gives 20 as the maximum.

## Rate limits

Observed: 16 calls at a spacing of at least 5.5 seconds, from 2026-11-28. No call answered HTTP 429, 500 or 503. So a wait of 5.5 seconds works. The reference gives 5 seconds as the wait that works; 5 seconds was not tried.

Not observed: a burst of calls with no wait. The owner ruled out a burst, to keep the owner's token safe. So the number of fast calls after which BGG throttles is unknown. The reference says that too many requests give HTTP 500 or 503.

## Authentication

Observed with `thing?id=13&stats=1` on 2026-11-28:

| Token | Answer |
|---|---|
| none | HTTP 401, body `Unauthorized. See https://boardgamegeek.com/using_the_xml_api` |
| wrong (`invalid-token`) | HTTP 401, empty body |
| valid | HTTP 200, XML with the item and its statistics |

The reference does not describe tokens, so this is a difference from it (see below).

`showprivate`:

- Without the owner's cookie: `collection?username={username}&showprivate=1` with the valid token answered HTTP 200 with an XML error, `Invalid username specified` (2026-11-28). `user?name={username}&guilds=1` answered HTTP 404 with an HTML page. The configured user name is not accepted by BGG, so this call does not show what `showprivate` returns without the cookie. It is still to be repeated with a user name that BGG accepts.
- With the owner's cookie: not yet observed. The owner runs `collection - private data` with the cookie and reports the HTTP status and whether private fields appear.

## Ranked browse

Which endpoints return games in BGG rank order.

| Endpoint | Returns games in rank order | Basis |
|---|---|---|
| `hot` | No | Observed on 2026-11-28. `hot?type=boardgame` answered 50 items numbered by their own hot rank. The BGG ranks of the first 10 items, from one `thing` call with `stats=1`, were 16251, 2992, 4893, 3021, 4697, 259, 1266, 47, 52 and 380. These are not in order. |
| `search` | No | Observed on 2026-11-28. `search?query=catan&type=boardgame` answered 138 items. The BGG ranks of the first 10 items were Not Ranked, Not Ranked, 16833, 31429, 625, Not Ranked, Not Ranked, 1404, Not Ranked and Not Ranked. These are not in order. |
| `collection` | Not observed | The `collection` call did not answer HTTP 200 with data (see Authentication). From the reference's parameter lists: it has no sort or rank parameter. |
| `thing`, `family`, `forumlist`, `forum`, `thread`, `user`, `guild`, `plays` | No | From the reference's parameter lists, not observed. The reference lists no sort or rank parameter for them. |

The CSV rank dump `https://boardgamegeek.com/data_dumps/bg_ranks`: the reference says it holds the name, id, rank and average rating of every game, and calls it the preferred way to get all names and ranks. One call with no cookie and no `Authorization` header answered HTTP 200 with an HTML page of the BGG site, not the CSV file (2026-11-28). The page text shows no sign-in, token or terms step, so what the dump needs is not known from this call. The dump file was not downloaded.

## Unsupported items

The reference says XML API2 does not support these.

- `geeklist`: the reference says the page is not yet updated to XMLAPI2.
- `thing` parameters `historical`, `from` and `to`: not supported.
- `thread` parameter `username`: not supported.

None of them has a request in the collection.

## Differences from the reference

- The reference does not describe tokens. XML API2 answers HTTP 401 without a valid bearer token (2026-11-28).
- The reference says a `thing` call takes at most 20 ids. A call with 21 ids answers HTTP 400 `Cannot load more than 20 items`. A `type` filter that removes some of the 20 ids lowers the number of items in the answer.
- An unknown user name on `user` answers HTTP 404 with an HTML page. The same name on `collection` answers HTTP 200 with an XML error `Invalid username specified`.

## Other observations

- `guild?id=1191&members=1&sort=username&page=1` answered HTTP 200 with 25 members (2026-11-28). The reference gives a page size of 25 for `guild`.
