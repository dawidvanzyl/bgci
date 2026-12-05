# UI Design Standard

The visual and wording rules for the bgci frontend. This document describes the existing
UI (`frontend/public/style.css` and `frontend/index.html`) and turns it into rules. A
mockup follows this document. Where a mockup and this document disagree, the
mockup governs that screen, and this document is updated afterwards.

> Code rules: `coding-standards-frontend.md`. Workflow rules: `coding-standards.md`.

---

## 1. Brand and Style

A dark, compact, card-based interface for a personal board game collection. The accent
colour is blue. Surfaces are layered dark greys. Corners are rounded. There is one theme.

The app is named `Box Dragon`. The logo appears in the header, left of the name, and as the
browser tab icon. The header logo is decorative (`alt=""`). The site serves the logo from
`frontend/public/`: an 80px header copy (`box-dragon-logo.png`) and 32px and 16px tab icons
(`favicon-32.png`, `favicon-16.png`). The copies are resized only, and the transparent
background stays.

## 2. Colours

All colours come from the CSS variables in `:root` of `style.css`. Do not add a colour
that a variable already covers.

| Token | Value | Use |
|---|---|---|
| `--bg` | `#0f1117` | Page background |
| `--surface` | `#1a1d27` | Header, cards, modals, dropdowns |
| `--surface2` | `#22263a` | Inputs, secondary buttons |
| `--border` | `#2e3250` | All borders, hover fill for secondary controls |
| `--accent` | `#4f7cff` | Primary action, focus ring |
| `--accent-h` | `#3a63e8` | Primary hover |
| `--danger` | `#e05252` | Destructive action |
| `--text` | `#e4e6f0` | Body text |
| `--text-muted` | `#8a8fa8` | Secondary text, hints |

Rules:
- Use `--accent` for exactly one primary action per view or dialog. Accent also marks focus,
  the active tab and the active view mode, and it is the line colour of the history charts
  (§6.9). It is also the text colour of the expansion count badge, and of the Stopped result
  badge and the blue ⚠ icon of the BGG sync status (§6.10).
- Use `--danger` only for actions that remove data. One exception: in the BGG history
  (§6.9), `--danger` marks a rating or rank that is worse than the snapshot before.
- In the BGG history (§6.9), a rating or rank that is better than the snapshot before uses
  `#8fd44e`, the text colour of the rating badge (`.badge-rating`). The Succeeded result badge
  of the BGG sync status (§6.10) uses the rating badge colours too. Use them for nothing else.
  They are not tokens.
- The amber colours of the BGG status banner (`#2a2410` background, `#5a4a1a` border,
  `#c8a840` text) are for BGG problems only: the BGG status banner, the inline warning box and
  the `failed` BGG status mark (§6.7), and the Failed result badge and the amber ⚠ icon of the
  BGG sync status (§6.10). They are not tokens.
- A new token needs a reason in the story. Add it to `:root` and to this table.

## 3. Typography

- Font: `'Segoe UI', system-ui, sans-serif`. Base size 15px.
- Page title (`h1`): 1.25rem, weight 700.
- Buttons: 14px, weight 600. Small buttons (`btn-sm`): 12px.
- Form inputs: 14px. Hints use `--text-muted`.

## 4. Layout and Spacing

- Page content is centred, with a maximum width of 1400px and 24px side padding.
- The header (60px) and the toolbar and sort controls stay at the top while the grid
  scrolls.
- The collection has five view modes: large, medium, small, list and details. The choice
  persists in `localStorage` under `bgci-view-mode`. A new game view must work in all five.
- Forms use a two-column grid. A field that needs the full width uses `full`.

## 5. Shapes and Elevation

- Standard radius: `--radius` (10px). Small controls: 6px. Pills and badges: 20px.
  Modals: 14px.
- Only modals, dropdowns and tooltips (§6.11) carry a shadow (`--shadow`). Cards use a border, not
  a shadow.

## 6. Components

### 6.1 Buttons

| Class | Use |
|---|---|
| `btn btn-primary` | The main action: `Save`, `+ Add Manually` |
| `btn btn-secondary` | Any other action: `Cancel`, `Sync BGG`, sort controls |
| `btn btn-danger` | Confirms a removal. Only inside a confirmation dialog. |
| `btn-icon` | Close (`×`) and other icon-only controls. Give it an `aria-label`. |
| `btn-sm` | A smaller button inside a card, row or chip area |

- A button that starts an async action shows a loading state with `setButtonLoading`,
  and text such as `Saving…` or `Removing…`. It clears with `clearButtonLoading`.
- Icon-only buttons need an `aria-label`, and either a `title` or a tooltip (§6.11).

### 6.2 Modals

- Structure: `modal-overlay` > `modal` > `modal-header` (title and `×` close), then the
  body, then an action row.
- Standard width: 620px at most. Confirmation dialogs use `modal-sm` (380px).
- Clicking the `×` or `Cancel` closes a dialog without saving. Clicking the overlay does
  not close it.
- The action row puts the secondary action (`Cancel`) left of the primary or danger
  action.

### 6.3 Confirmation dialog (removal)

- Title or message names the item: `Remove "{game name}" from your collection?`
- Buttons: `Cancel` (secondary) and `Remove` (danger).
- The danger button shows `Removing…` while the request runs.

### 6.4 Forms

- Every input has a visible `label` linked with `for`. Required fields end with `*`.
- Numeric inputs set `min` and `max` where the domain has a bound.
- A field hint is a `span.hint` inside the label.

### 6.5 Dropdowns and chips

- Dropdowns (`.dropdown`) open under their trigger and close on selection or outside click.
  A dropdown is as wide as its trigger. Two exceptions: the BGG sync status panel (§6.10) is
  400px wide and right-aligned under its trigger, and the weight scale (§6.11) is 280px wide.
- Sort criteria show as chips (`sort-chip`). Each chip has a direction toggle and a remove control.

### 6.6 Status and empty states

- BGG unavailable or not configured: BGG controls are disabled and a status banner
  explains why. The collection still loads. The BGG sync status stays open and shows its
  stored values (§6.10).
- An empty collection shows the `empty-state` message with a hint to search BGG or add a
  game manually.

### 6.7 BGG status and inline warning

The BGG badge shows the status of the BGG write for a game or expansion that came from BGG. A
game or expansion added by hand has no BGG badge and no status.

- The status mark sits inside the BGG badge, after the logo. `sent` has no mark. `pending`
  shows the glyph `…` and the word `Pending` in the colours of a plain badge. `failed` shows
  the glyph `!` and the word `Failed` in the colours of the BGG status banner. Never use the
  danger colour. Add no token and no shadow.
- The mark is 16px high, with a `6px` radius, bold 10px text and a 4px left margin.
- The word shows on large cards, list rows, details cards and expansion rows. Small and
  medium cards show the glyph only.
- The badge `title` has two lines: the status sentence, then `View on BoardGameGeek`. The
  `aria-label` is `BGG: {sentence}`. Sentences: `In your BGG collection`,
  `Waiting to be added to your BGG collection`, `Adding to your BGG collection failed`.
- Each owned expansion that came from BGG shows the same badge after its name and year and
  before its rating. A click on the badge opens BGG and does not toggle the row.
- When BGG is unavailable the badge keeps its disabled look, the mark dims with it, and the
  `title` and `aria-label` are `BGG unavailable`.
- After an add or a remove no banner and no toast shows. The game appears with `Pending`
  or leaves the collection at once.
- The amber inline warning box (`.bgg-write-warning--inline`, the colours of the BGG status
  banner, `10px` radius, border on all sides) shows the message of a refused add. It sits above
  the control that failed: the `Add from BGG` Cancel / Save row (with a 16px top margin), the
  Known BGG expansions row, or the BGG search row. It has no close button and leaves after
  5 seconds. The BGG search row shows every error in this box, in place of the browser alert.
  Other errors on the modal and on the Known BGG expansions row keep the plain inline error.

### 6.8 BGG rating count and last refresh

A game or expansion that came from BGG stores its BGG rating count and the date it last
changed because of an automatic refresh from BGG. A game or expansion added by hand has
neither value and shows nothing new. The app also stores the BGG rank. The rank shows only
in the History tab (§6.9).

- On cards, rows and expansion rows the count goes on the rating badge. A game with no rating
  badge shows no count there.
- Large, medium and small cards: the rating badge does not change. It gets a `title` with the
  count, for example `52.9k ratings`.
- List rows, details cards and expansion rows: the count goes inside the rating badge, after
  the rating and a `·`, for example `★ 8.6 · 52.9k`. The badge keeps its colours, size and
  position. Its `title` is the same as on cards. A badge with no count shows the rating only.
- Info modal hero: one line directly under the title, class `info-hero-updated` (11px,
  `--text-muted`, the hero badge size). The line is `{count} ratings · Updated from BGG
  {relative date}`. With no refresh date the line is `{count} ratings`. With neither value
  the line is left out. The hero rating `★ 8.6` does not change.
- The refresh date shows only in the info modal hero.
- When BGG is unavailable, the count, its `title` and the hero line stay as they are. They
  are stored values. Only the BGG badge takes its disabled look (§6.7).
- Count format:
  - Below 1,000: the full number (`842`).
  - From 1,000: one decimal and `k` (`52.9k`). A whole value drops the decimal (`12k`).
  - From 1,000,000: the same rule with `M` (`1.2M`, `2M`).
  - Text: `{count} ratings`. One rating is `1 rating`.
- Relative date: `today`, `yesterday`, `N days ago` (under 7 days), `N weeks ago`,
  `N months ago`, `N years ago`. The full date does not show, except in the History tab
  (§6.9).
- Relative time: a value that has a time of day, such as a run of the BGG sync status
  (§6.10), uses `just now` (under 1 minute), `N minutes ago`, `N hours ago` (under 24 hours),
  and then the relative date from `yesterday` on. One minute is `1 minute ago`, one hour is
  `1 hour ago`. A time in the future uses the same units: `in N minutes`, `in N hours`.

### 6.9 BGG metric history

Each automatic refresh from BGG that changes the BGG rating, weight, rating count or rank of
a game or expansion stores a snapshot of those four values with its date. The first snapshot
is the values when the game or expansion was added.

- History tab: a third tab, after Info and Expansions, in the info view only. It shows only
  for a game that came from BGG. A game added by hand has no History tab. The edit form keeps
  the Info and Expansions tabs. The existing tabs do not change.
- The tab shows a game from BGG that has no snapshots in the same way as any other game from
  BGG.
- Content, top to bottom:
  - `Trend`: four small charts in a two-column grid, one each for rating, weight, rating
    count and rank. Each chart has a 1px `--border` and the `--radius` corners. The line and
    its points are `--accent`. The last point is larger. The rank chart is upside down, so
    #1 is at the top and up means better on all four charts. A history longer than 10
    snapshots shows only the last point.
  - `Snapshots ({n})`: a table with the columns Date, Status, Rating, Weight, Ratings and
    Rank, newest first. The Status cell of the first snapshot holds a plain `Added` badge. The
    other Status cells are empty. The Date cell holds only the date.
  - Date and Status are left-aligned, with their headings, and as narrow as their content.
    The other columns are right-aligned, and the right edge of each value lines up with the
    right edge of its heading text.
  - Rating and Rank end with a fixed 38px mark slot (`hist-slot`, 6px gap). The heading has
    the same empty slot, so a row with no mark keeps the alignment.
  - Heading and body cells have the same padding: `7px 12px`.
- Section titles use `exp-section-title`. The new classes start with `hist-`. They add no
  token, font or shadow.
- Formats:
  - Date: `2026-12-03`.
  - Rating and weight: one decimal.
  - Rating count: the compact form of §6.8 (`52.9k`).
  - Rank: `#123`. A snapshot with no rank shows `Not ranked` in `--text-muted`.
- Change from the snapshot before:
  - Rating: `+0.1` or `−0.1` (minus sign U+2212), in the mark slot after the value.
  - Rank: `▲ 3` when the rank number went down (better), `▼ 3` when it went up (worse).
  - Better is `#8fd44e`, worse is `--danger` (§2). Each mark has a `title`, for example
    `Up 0.1 from the snapshot before`.
  - No mark shows when the value is the same at the shown precision, on the first snapshot,
    or on the first ranked snapshot after `Not ranked`. Weight and rating count show no mark.
- One snapshot: the charts are replaced by the line `No changes from BGG since this game was
  added. The charts show after the first change.`
- Long history: the table shows the newest 10 rows and a `Show all {n} snapshots` button
  (`btn btn-secondary btn-sm`). The button adds the other rows in place and then leaves. The
  charts always show all snapshots.
- The modal can grow to its `max-height` (90vh). The panel under the tab bar then scrolls.
- States:
  - Loading: `Loading history…` in `--text-muted`, with no spinner.
  - Error: `Could not load the history for this game. Check that the app is running, then
    try again.` with a `Try again` button (`btn btn-secondary btn-sm`).
  - No snapshots: `No history for this game yet. A snapshot is saved the next time a refresh
    from BGG changes its rating, weight, rating count or rank.`
- When BGG is unavailable, the History tab does not change. The snapshots are stored values.
- Expansions: an expansion that came from BGG shows its history inside its expanded row
  (`exp-owned-detail`), between the description and `View on BGG`. A bordered line
  `History · {n} snapshots, last change {date}` with the `exp-toggle-btn` ▼ starts closed. A
  click on the line opens the table under it, and the ▼ turns. The table has no Rank column
  and there are no charts. An expansion added by hand shows no History line.

### 6.10 BGG sync status

Two background jobs run against BGG. The membership sync adds games that are new in the
owner's BGG collection and removes games that left it. It runs daily, and when the owner
clicks ↻ Sync BGG. The refresh updates the stored details of games. It runs daily. Each run
ends with a result: succeeded, failed (an error ended the run) or stopped (BGG was
unavailable, so the run is tried again later). A refresh run also has a count of changed
games and a count of failed games, with the names of the failed games.

- Status text: a muted text button (`sync-status-line`, 13px, `--text-muted`, the hover of
  `btn-icon`) in `header-actions`, left of ↻ Sync BGG. It shows without a click. The ↻ Sync
  BGG button does not change.
- The text names the last membership sync: `Synced {time}`, `Sync stopped {time}`,
  `Sync failed {time}`. With no run yet, the text is `Not synced yet`.
- Icon: the glyph ⚠ (U+26A0 with U+FE0E, the text form), after the text, 6px apart, 13px
  bold.
  - Amber (`#c8a840`) when the last membership sync failed, or the last refresh failed or
    has failed games.
  - Blue (`--accent`) when the last membership sync stopped.
  - When both apply, the icon is amber. A succeeded run shows no icon.
  - The icon is `aria-hidden`. The button `title` and `aria-label` give the full sentence,
    for example `Sync failed just now. Could not read your BGG collection.`
- Panel: a click on the status text opens a dropdown panel (`dropdown sync-panel`), 400px
  wide, right-aligned under the text. It closes on outside click (§6.5). It has three
  sections, each with an `exp-section-title`: `Membership sync`, `Refresh` and
  `Recent errors`.
  - Membership sync: the result badge, a `·` and the time. Under it:
    `Runs daily and when you click Sync BGG`, then `Next run in {time}`. A stopped run adds
    `BGG was unavailable.` A failed run adds its short message.
  - Refresh: the result badge, a `·` and the time. Under it: `{n} games changed · {n}
    failed`, then `Next run in {time}`.
  - A job with no run yet shows `No run yet` in `--text-muted`, then its next run.
- Result badge (`badge sync-result`): the word, bold. It reuses the colours of an existing
  badge. Never use `--danger`.
  - `Succeeded`: the rating badge colours (`#2a3a1a`, `#3e5a26`, `#8fd44e`).
  - `Stopped`: the expansion count badge colours (accent at 15% and 35%, `--accent` text).
  - `Failed`: the BGG status banner colours (`#2a2410`, `#5a4a1a`, `#c8a840`).
  - A refresh that ends with failed games is `Succeeded`. The failed count and an error row
    show the problem.
- Recent errors: the newest 5, newest first.
  - The list holds failed runs, stopped runs, refresh runs with failed games, and failed
    manual syncs. A manual sync shows the job `Membership sync (Sync BGG)`.
  - Each row (`sync-error-item`, `--surface2`, a 1px `--border`, `--radius`) starts closed. It
    shows the time, a `·`, the job and the result badge, then the message on one line, cut
    with …. A refresh that succeeded with failed games has no badge in its row.
  - The `exp-toggle-btn` ▼ opens the row: the full message, and every failed game as a
    `tag`. The ▼ turns.
  - With more than 5 errors, a `Show all {n} errors` button (`btn btn-secondary btn-sm`)
    adds the other rows in place and then leaves.
  - No errors: `No errors.` in `--text-muted`.
- Times use the relative time of §6.8: `2 hours ago`, `Next run in 22 hours`.
- Manual sync in progress: the button shows `Syncing…` (§6.1) and is disabled. The status
  text and the panel keep the last finished run until the sync ends.
- Manual sync failed: no message shows beside the button. The status text reads
  `Sync failed just now` with the amber icon until the next run. The error is the newest row
  in the panel.
- BGG unavailable: the BGG status banner shows and the BGG controls are disabled, ↻ Sync BGG
  included (§6.6). The status text stays enabled, and the panel shows the stored values.
- The status lives in the header, so it is the same in all five view modes.
- The new classes start with `sync-`. They add no token, font or shadow.

### 6.11 Tooltips and the weight scale

- A tooltip (`.tip`, inside a `.tip-host` with its trigger) shows under its trigger, centred,
  with a small arrow. It shows after 0.3s on hover and at once on keyboard focus, and hides on
  Escape or when the pointer or focus leaves.
- A tooltip uses `--surface2`, `--border`, `--shadow` and 12px text. A bold part uses
  `--text`; the rest uses `--text-muted`. It has one line, and it never holds a control.
- A tooltip near the right edge of its container aligns to the right (`.tip-end`).
- A control with a tooltip has no native `title`. The tooltip has `role="tooltip"` and the
  control points to it with `aria-describedby`.
- The weight scale (`.weight-scale`) is a dropdown panel (§6.5) that is 280px wide and
  left-aligned under the weight badge. It uses the five level colours and no other colour.
- Placement stays inside the viewport and, in a dialog, inside the dialog. A tooltip is
  centred. If it does not fit, it is left-aligned (`.tip-start`), and if that does not fit, it
  is right-aligned. The weight scale is left-aligned, else right-aligned
  (`.weight-scale--end`).
- The weight badge is a button. It shows the tooltip
  `BGG weight {w} / 5 · {level} ({range})`, with the weight to two decimals. A click opens the
  weight scale, and a second click, an outside click or Escape closes it. Only one scale is
  open at a time. The click does not open the game dialog or expand a list row.
- A weight belongs to the first level whose upper bound is equal to or greater than the
  weight. A weight above 5.0 belongs to Grandmaster. A game with no weight has no badge.

  | Level | BGG weight | Colour |
  |---|---|---|
  | Apprentice | 1.00–1.50 | `#9e9e9e` |
  | Journeyman | 1.51–2.40 | `#4caf50` |
  | Adept | 2.41–3.40 | `#2196f3` |
  | Expert | 3.41–4.20 | `#9c27b0` |
  | Grandmaster | 4.21–5.00 | `#ff9800` |

## 7. Wording

- Use sentence case for labels and messages. Use Title Case only for the app title.
- Use the user's words: "collection", "game", "expansion".
- A removal says `Remove`, never `Delete`. (The code uses `Delete` in names; the UI does
  not.)
- Verbs in buttons: `Save`, `Cancel`, `Remove`, `Add`, `Sync BGG`. A progress label ends
  with `…` and uses the `-ing` form.
- Error messages say what failed and, where possible, what the user can do. They never show
  a raw exception or a stack trace.
- Glyphs are functional, never decoration, and there is no icon set: ★ for rating and best
  players, ⏱ for play time, ↻ for sync, × for close, and ⚠ for a BGG sync problem (§6.10).
  Use the text form of ⚠ (U+26A0 with U+FE0E), not the emoji.

## 8. Checklist

Before a UI story is done:

- [ ] Colours, radius and shadow come from tokens.
- [ ] One primary action per view or dialog. Danger only for removal.
- [ ] Async buttons show a loading state and recover on failure.
- [ ] Every input has a label. Icon-only buttons have an `aria-label`, and a `title` or a
  tooltip (§6.11).
- [ ] The screen works in all five view modes, or the story says why not.
- [ ] The screen works with BGG unavailable.
- [ ] Wording follows §7.
- [ ] The result matches the cited mockup.
