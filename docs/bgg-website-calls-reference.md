# BGG website calls

This is the reference for the API's BGG write client (`BggWriteHttpClient`). It records the calls the BoardGameGeek website makes to add a game to a collection and to remove one.

Source: captured from the BoardGameGeek website in Chrome, signed in with the test account, by recording the page's own requests.
Capture date: 2026-11-09.
Test game: Wingspan, BGG id 266192.

BGG can change these calls at any time. They are not a public API. Check them again before you rely on them.

Values that are secret are shown as placeholders such as `{SESSION_ID}`. No password, cookie value or token is in this section.

All calls go to `https://boardgamegeek.com`. The page makes them with XHR from a signed-in browser session.

### Login

| Field | Value |
|---|---|
| Method | `POST` |
| Endpoint | `/login/api/v1` |
| Request headers | `Content-Type`, `Accept` |
| Body | JSON. The field names are in the note below. |
| Response that shows success | HTTP 204. The response has no body. |

Note on the body: the developer did not open the login payload, because it holds the password. The owner reads the field names in Chrome's Network view. Owner-reported structure: `{ "credentials": { "username": "{USERNAME}", "password": "{PASSWORD}" } }`. There are two fields, both inside one `credentials` object, and no other fields.

The website sends only `Content-Type` and `Accept`. It does not send `X-KL-Ajax-Request` or `Origin` on the login call.

### Add

| Field | Value |
|---|---|
| Method | `POST` |
| Endpoint | `/api/collectionitem` |
| Request headers | `Accept`, `Content-Type: application/json`, `X-KL-Ajax-Request: Ajax_Request` |
| Body | JSON, see below |
| Response that shows success | HTTP 200 with the body `{"message":"Item saved"}`. The body has no `collid`. |

Body, with the game id and name as example values:

```json
{
  "item": {
    "collid": 0,
    "pp_currency": "USD",
    "cv_currency": "USD",
    "objecttype": "thing",
    "objectid": "266192",
    "status": { "own": true },
    "objectname": "Wingspan",
    "acquisitiondate": null,
    "invdate": null
  }
}
```

`collid: 0` means a new item. The same call, sent twice, makes two collection items for the same game.

### Collection item id lookup

The website reads the owned item after an add. This call gives the `collid`.

| Field | Value |
|---|---|
| Method | `GET` |
| Endpoint | `/api/collections` |
| Query fields | `objectid` (the BGG id), `objecttype=thing`, `userid` (the numeric BGG user id of the signed-in account) |
| Request headers | `Accept`, `X-KL-Ajax-Request: Ajax_Request` |
| Response that shows success | HTTP 200 with JSON `{ "items": [ { "collid": "{COLLID}", "objectid": "266192", "objecttype": "thing", "status": { "own": true }, ... } ] }`. `items` is an empty list when the game is not in the collection. |

The `collid` is a string of digits.

The add drawer also calls `GET https://api.geekdo.com/api/collections` (header `Accept`) for item details. It is not needed for a write.

The write client does not use `/api/collections`. It finds the `collid` with the XML API call `xmlapi2/collection?username={USERNAME}&id={bggId}&own=1` and the bearer token.

The XML API call `GET /xmlapi2/collection?username={USERNAME}&id={bggId}&own=1` is not used by the website to find the item. Called from the signed-in page with no token, it returns HTTP 202 on the first call after an add, and HTTP 200 with the item from about 1.5 seconds later.

### Remove

| Field | Value |
|---|---|
| Method | `DELETE` |
| Endpoint | `/api/collectionitem/{collid}` |
| Request headers | `Accept`, `X-KL-Ajax-Request: Ajax_Request` |
| Body | none |
| Response that shows success | HTTP 200 with the body `{"message":"Item removed from collection"}`. |

In the website, this call runs after the user picks Edit, then Delete from Collection, then confirms Yes, Delete.

### Cookies

The session cookies are HttpOnly. Chrome did not show them to the page script, so their names were not captured. The API write client keeps the session cookies from the login response itself, because its HTTP handler has cookie handling turned off. The cookies that the page script can see are only analytics and consent cookies: `_ga`, `__gads`, `__gpi`, `__eoi`, `FCCDCF`, `_ga_*` and `FCNEC`. They are not needed for a write.

If the exact session cookie names are needed, read them in Chrome DevTools under Application, Cookies, and replace each value with a placeholder such as `{SESSION_ID}`.

## Owner data spike (#75)

Captured on 2026-12-13 in Chrome, signed in with the test account. Test game: Action Test, BGG id 3179.

### My rating

| Action | Call | Result |
|---|---|---|
| Read | `GET /api/collectionitem/{collid}` | `item.rating` and `item.rating_tstamp` |
| Change | `PUT /api/collectionitem/{collid}` with body `{"item": {...}}` | HTTP 200 `{"message":"Item updated"}` |
| Clear | The same `PUT` with `rating` set to 0 | The item stays |

- A rating does not need ownership. Rating a game that was not in the collection made an item with no status. The body of that first call was not captured.
- `PUT` replaces the item. A partial body erased the comment, the private comment and the price paid. A body without `rating` set the rating to 0. Read the item first, change `rating`, and send the whole item.
- The same `PUT` twice makes no duplicate. `rating_tstamp` does not change on the second call.
- BGG does not reject bad values. 0.5 is stored as 1. 11 and -1 are stored as 0, which erases the rating. Box Dragon must validate before it sends. 7.25 is kept, and 6.123456 is stored as 6.12346.
- `null` and `"N/A"` also clear the rating.

### Poll votes: weight, player count and recommended age

The three votes use the same calls. A vote does not need ownership.

| Action | Call |
|---|---|
| Find the poll | `GET /geekitempoll.php?action=view&itempolltype={type}&objectid={id}&objecttype=thing`, which returns `poll.pollid` |
| Read my vote | `GET /geekpoll.php?action=results&pollid={pollid}`, field `pollquestions[].results.answers` |
| Vote or change | `POST /poll/answer` with JSON `{"pollid": "{pollid}", "action": "answer", "q{question}r{row}": "c{column}r{row}"}` |
| Remove | `POST /geekpoll.php` with JSON `{"pollid": "{pollid}", "action": "clear"}` |

Each call answers HTTP 200. A signed-out vote also answers HTTP 200, with an HTML "requires you to login" message and no change, so check that the body has `poll`. A signed-out rating add answers 403. The POST calls send `Content-Type: application/json`, `X-KL-Ajax-Request: Ajax_Request` and an `Origin` header.

The poll id differs per game. The question and column ids were the same on Action Test (3179) and Wingspan (266192).

| Vote | `{type}` | Question | Rows | Columns |
|---|---|---|---|---|
| Weight | `boardgameweight` | 90859 | 844150 | 844145 to 844149 are 1 to 5 |
| Minimum age | `playerage` | 6930 | 68233 | 68221 to 68232 are 2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21 and up |
| Maximum age | `playerage` | 6931 | 68246 | 68234 to 68245, the same ages |
| Player count | `numplayers` | 2688 | From 24625 for 1 player | 24621 Best, 24622 Recommended, 24623 Not Recommended |

- The same vote twice keeps one voter and makes no duplicate.
- Age: the questions are independent. A vote for one keeps the other. An answer with no keys changes nothing.
- Player count: one call replaces all rows. A row that is not sent loses its vote.
- The last player-count row is "more than N". N differs per game, so read the row labels.
- Clear removes every answer of the poll, so it also removes both age votes.
- BGG does not reject an unknown column id. It stored 999999 as a weight vote. Box Dragon must validate before it sends.

### Reading my values (#191)

The jobs service reads my rating and my three votes with the signed-in session of the writes. Every read sends `Accept: application/json`, `X-KL-Ajax-Request: Ajax_Request` and the session cookie, which carries `bggusername`. Without that cookie the poll calls run signed out.

| Value | Call | Field |
|---|---|---|
| Rating | `GET /api/collectionitem/{collid}` | `item.rating`. A number or a numeric string from 1 to 10 is kept as it is. `0`, `null`, `"N/A"` or no field is no rating. |
| Poll id | `GET /geekitempoll.php?action=view&itempolltype={type}&objectid={id}&objecttype=thing` | `poll.pollid` |
| Votes | `GET /geekpoll.php?action=results&pollid={pollid}` | `pollquestions[].results.answers[]` with `choiceidrow` and `choiceidcolumn`, and the rows in `pollquestions[].results.question.choicesr[]` with `choiceid` and `choicetext` |

- The collection item is read first. A 401 or 403 gets one new login and one repeat. An HTTP 404 means BGG has no such item. That fails only that game and the run goes on. Any other status fails the whole run.
- A poll view without `poll`, or a results body without a `pollquestions` array, is a signed-out answer (HTTP 200 with an HTML page). The reader gets one new login and repeats that call once. If the answer is signed out again, the run ends and stores nothing.
- No answer for a poll is no vote. It is never read as a failure.
- Weight: the answer on row 844150. Columns 844145 to 844149 are 1 to 5.
- Age: only the answer on row 68233 is read. An answer on row 68246 (the maximum age) is ignored.
- Player count: the rows answered in column 24621 (Best). Each count is the `choicetext` of its row, as BGG sends it, in the order of `choicesr`. A Best row that is not in `choicesr` fails that game.
- An answer in a column that is not in the tables above fails that game. BGG does not reject an unknown column id, so the reader does.
- Ids may come as numbers or as strings.
- Not verified against the real BGG: that `pollquestions` is at the root of the results body, the field names of a `choicesr` entry, the text of the plain rows, the text of the last row ("more than N"), and the HTTP 404 of a missing collection item. A capture with Bruno (requests 7 and 9 to 12, test account) wins over this text. The live writer suite confirms the shapes. It is not known whether a signed-out read of the results also answers HTML. The collection item read answers 401 or 403 when signed out, so a passing collection read comes first.

### Writing my rating (#192)

The jobs service sends a rating in three steps, all under the step name `rating`:

1. `GET /api/collectionitem/{collid}` reads the whole item. A 401 or 403 gets one new login. Any other status except 200 fails the step.
2. The client changes only `item.rating`: the new value, or `0` for a clear. Every other field stays as it came.
3. `PUT /api/collectionitem/{collid}` sends `{"item": ...}`. The answer must be `{"message":"Item updated"}`.

BGG stores bad values without an error, so the client refuses a rating that is not 1 to 10 in steps of 0.5 before any call.
A rating of a game with no collection item is not sent: the rating waits for the add of the game. The live writer suite adds a rating of 7.5 to the test item, reads it back, clears it with `0` and reads that back, before it removes the item.

### Writing my weight vote (#194)

The jobs service sends a weight vote in three steps, all under the step name `weight vote`. It needs no collection item.

1. `GET /geekitempoll.php?action=view&itempolltype=boardgameweight&objectid={id}&objecttype=thing` finds `poll.pollid`. A 401 or 403 gets one new login and one repeat. A 200 with no `poll` is a signed-out answer and gets the same one new login and one repeat. Any other status fails the step.
2. A vote is `POST /poll/answer` with `{"pollid":"{id}","action":"answer","q90859r844150":"c{column}r844150"}`, where the column is 844145 to 844149 for the levels 1 to 5. A clear is `POST /geekpoll.php` with `{"pollid":"{id}","action":"clear"}`. Both send `Content-Type: application/json`, `X-KL-Ajax-Request: Ajax_Request`, the session cookie and an `Origin` header with the origin of the BGG address.
3. The answer must be HTTP 200 with a `poll` field in the JSON body. A 200 with no `poll` is a signed-out vote and gets one new login and one repeat. If the repeat has no `poll` either, the step fails with `BGG weight vote was not stored`, and the request is not marked sent. A 429, 502, 503 or 504, a transport failure or a time out is "BGG unavailable", so the send waits and retries.

BGG stores an unknown column id without an error, so the client refuses a level that is not 1 to 5 before any call.
The live writer suite votes 3 on the test game, reads the vote back, clears it and reads back no vote, and queues one more clear when a vote may be left. This step also confirms the poll read shapes. It runs only with the LiveTest settings.

### Writing my age vote (#195)

The jobs service sends an age vote in the steps below, all under the step name `age vote`. It needs no collection item. The age poll holds two questions: the minimum age (question 6930, row 68233) and the maximum age (question 6931, row 68246). Box Dragon sets and clears only the minimum age. The maximum age stays as the owner set it on the BGG website.

1. `GET /geekitempoll.php?action=view&itempolltype=playerage&objectid={id}&objecttype=thing` finds `poll.pollid`, with the same login repeat rules as the weight vote.
2. A vote is `POST /poll/answer` with `{"pollid":"{id}","action":"answer","q6930r68233":"c{column}r68233"}`, where the column is 68221 to 68232 for the ages 2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18 and 21. It sends only the minimum age answer, because an answer for one question keeps the other.
3. A clear removes every answer of the poll, so it removes the maximum age too. The job therefore:
   1. reads the poll results (`GET /geekpoll.php?action=results&pollid={pollid}`) and takes the answer on row 68246, columns 68234 to 68245 for the same twelve ages;
   2. records that value (or none) on the request row (`kept_maximum_age` and `maximum_age_read_at`) before it clears;
   3. sends `POST /geekpoll.php` with `{"pollid":"{id}","action":"clear"}`;
   4. when a maximum age was read, sends `POST /poll/answer` with `{"pollid":"{id}","action":"answer","q6931r68246":"c{column}r68246"}`, so the maximum age is kept.
   If the maximum age cannot be read, the attempt fails and no clear is sent.
4. Each post must answer HTTP 200 with a `poll` field in the JSON body, as for the weight vote.

A recorded maximum age is the one source of truth for "BGG's poll may be cleared and the maximum age must be sent again":

- a retry of the clear (the slow retry or `Retry now`) answers the recorded value again and never reads BGG again, because BGG may already have lost it;
- a newer age request for the same game that replaces a failed clear carries the recorded value, until an age request is sent. A vote that carries a value sends the minimum age answer and then the maximum age answer;
- a Cancel send or Cancel clear of an age request that has a recorded value is refused with `409 age-clear-reached-bgg`. The game keeps its value and its chip.

BGG stores an unknown column id without an error, so the client refuses an age, or a maximum age to keep, that is not one of the twelve before any call. The API refuses a vote that is not one of the twelve ages before it stores or queues anything.

In the job log, `keptMaximumAge` is the maximum age the attempt used. A sent row of a first attempt that kept 14 holds 14, and a vote with nothing to keep holds null. A failed row is built from the request as it was loaded at the start of the attempt, so it holds the value recorded before that attempt. The value an attempt records is in the request row and in the rows of the next attempt.

The live writer suite puts a maximum age of 14 on the test game first (a clear that keeps 14), votes 10 and reads back 10 and 14, clears the vote and reads back no minimum age and 14, then clears the poll and reads back neither age. This step also confirms the shapes of the `playerage` results. It runs only with the LiveTest settings.

### Verified from Bruno

Confirmed on BGG on 2026-12-13: the rating change (request 8), the weight, minimum age, maximum age and player-count votes (13, 14, 16), clearing the three polls (15) and removing the collection item (4). Request 1 must set the `bggusername` cookie. Without it the writes ran signed out.

### Not verified

- Request 6, which rates a game that has no collection item. The body of that website call was not captured.
- Clearing a rating with `rating: 0` from Bruno. It works from the browser.
- The XML API read of my rating for an item with no status.

### Recording note

The page wraps `XMLHttpRequest`, so a recorder on `XMLHttpRequest.prototype` sees nothing. A HAR file from Chrome DevTools has the calls. It can contain session cookies, so delete it after use and never commit it.
