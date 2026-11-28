# BGG XML API2 findings

This file records what live calls to the BGG XML API2 showed. It sits beside `docs/bgg-xml-api2-reference.md`. The reference is not changed. A difference between the reference and a live answer is recorded here.

Each finding states how it was observed: the request, the count, the HTTP status, a short answer excerpt and the date. The owner's BGG user name appears as `{username}`. No token, password, cookie or private value appears in this file.

Status of the observations: none made yet. The live calls need the owner's bearer token in the ignored file `bruno/.env`. That file did not exist when the collection was built. Every section marked "Not yet observed" is to be filled from the live run. Sections that rest on the reference say so.

## Batch size of thing

Not yet observed. The planned calls are one `thing` call with 20 ids, one with 21 ids, and one with 25 ids only if the call with 21 ids succeeds. The reference documents 20 as the maximum.

## Rate limits

Not yet observed. The live run waits at least 5 seconds between calls. It stops at the first HTTP 429, 500 or 503 and records the call number.

Not observed by design: a burst of calls with no wait. The owner ruled out a burst on 2026-11-28, to keep the owner's token safe. So the number of fast calls after which BGG throttles is unknown. The reference says that too many requests give HTTP 500 or 503, and that a wait of 5 seconds works.

## Authentication

Not yet observed. The planned calls are `thing?id=13&stats=1` with no token, with a wrong token and with the valid token, and `collection - private data` with no cookie. The owner runs `collection - private data` once with the cookie and reports the HTTP status and whether private fields appear.

## Ranked browse

Which endpoints return games in BGG rank order.

| Endpoint | Returns games in rank order | Basis |
|---|---|---|
| `hot` | Not yet observed | To be compared with the BGG ranks that one `thing` call with `stats=1` returns for the same ids. |
| `search` | Not yet observed | To be compared with the BGG ranks that one `thing` call with `stats=1` returns for the same ids. |
| `collection` | Not yet observed | Observed only if the answer of the private-data call is HTTP 200. Otherwise it stays from the reference's parameter lists, not observed. |
| `thing`, `family`, `forumlist`, `forum`, `thread`, `user`, `guild`, `plays` | No | From the reference's parameter lists, not observed. The reference lists no sort or rank parameter for them. |

The CSV rank dump `https://boardgamegeek.com/data_dumps/bg_ranks`: the reference says it holds the name, id, rank and average rating of every game, and calls it the preferred way to get all names and ranks. What the dump page needs (sign-in, token or terms) is not yet observed.

## Unsupported items

The reference says XML API2 does not support these.

- `geeklist`: the reference says the page is not yet updated to XMLAPI2.
- `thing` parameters `historical`, `from` and `to`: not supported.
- `thread` parameter `username`: not supported.

None of them has a request in the collection.

## Differences from the reference

Not yet observed.
