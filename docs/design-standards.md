# UI Design Standard

The visual and wording rules for Shelf, the bgci frontend that epic #162 builds. They cover the
desktop layout and the phone layout. The source of the rules is the reference design
`.design/epic-redesign-b.html`. This document holds every value and string itself.

- A screen that is not yet rebuilt keeps its old styles until its story replaces it.
- This document ranks under the shared coding standard (`coding-standards.md` §4).
- A mockup follows this document.
- When a mockup breaks this document, raise it with the owner. Do not copy the difference silently.
- When this document and the reference design are silent, ask the owner. Do not invent a rule.

> Code rules: `coding-standards-frontend.md`. Workflow rules: `coding-standards.md`.

---

## 1. Brand and Style

A dark aubergine theme with a lilac accent. Type is Space Grotesk. Buttons are pills. Games show
as rounded cover cards.

- There is one theme. There is no light theme and no theme switch.
- The app is named `Box Dragon`.
- The logo shows in the top bar, left of the name, and as the browser tab icon.
- The header logo is decorative (`alt=""`).
- The site serves the logo from `frontend/public/`: an 80px header copy (`box-dragon-logo.png`) and
  32px and 16px tab icons (`favicon-32.png`, `favicon-16.png`).
- The copies are resized only, and the transparent background stays.

## 2. Colours and Contrast

### 2.1 Tokens

Colours come from the CSS variables in `:root`. Do not add a colour that a variable already covers.

| Token | Value | Use |
|---|---|---|
| `--bg` | `#17101F` | Page background, ring of the phone status dot, points of the one-metric chart |
| `--s1` | `#22182F` | Cards, panels, family band, sheets, state boxes, plain pill buttons, search, bottom tab bar |
| `--s2` | `#2D2140` | Expansion strip, expansion cards, rows in a panel, form fields, charts, track of the segmented switch, active top tab |
| `--line` | `#3E3056` | Dividers, borders, tree rule, grab handle, chart grid |
| `--text` | `#F4EEFA` | Body text, chart guide line |
| `--muted` | `#B8A9CB` | Secondary text, inactive tabs, weight line of the stacked chart, ring of an `off` job |
| `--accent` | `#C9A2FF` | Primary action, links, focus ring, pressed state, rating line, expansion tag and rule |
| `--on-accent` | `#1A0F2B` | Text on `--accent` |
| `--ok` | `#8FE3AE` | Sent, succeeded, added, updated today, a better value |
| `--pend` | `#86C8FF` | Pending status, ratings line of the stacked chart |
| `--fail` | `#FF8A7A` | Failed status, the danger action, a worse value |
| `--stale` | `#F5B544` | Old values and warnings |

Rules:
- Use one primary action in each view or sheet.
- Use `--fail` for failed status, removal and a worse value only.
- Use the status colours (`--ok`, `--pend`, `--fail`, `--stale`) for status only. The other uses are
  removal and a worse value (`--fail`), a better value (`--ok`) and the ratings line of the stacked
  chart (`--pend`).
- A new token needs a reason in the story. Add it to `:root` and to this document.

### 2.2 Fixed values

These values are not tokens. Use each one only as this table says.

| Value | Only use |
|---|---|
| `#0B2236` | Text on `--pend` in a cover flag and a chip |
| `#2A0B06` | Text on `--fail` (cover flag, chip, solid danger button, Pulse badge) and on the `--stale` Pulse badge |
| `#2B1A00` | Text on `--stale` in a cover flag and a chip |
| `#fff` | Initials on mini covers and phone covers, and the text of the `By hand` cover flag |
| `rgba(255,255,255,.92)` | Initials on desktop covers |
| `rgba(255,255,255,.06)` | Shimmer of a skeleton |
| `#372A4D` | Hover of an expansion card |
| `--fail` at 14% | Ground of the `fail` banner and callout |
| `--pend` at 14% | Ground of the `pend` callout |
| `--stale` at 12% | Ground of the `warn` banner and the `stale` callout |
| `--ok` at 16% | Ground of the `sent` chip |
| `rgba(23,16,31,.92)` | Glass ground of the top bar, with an 8px blur |
| `rgba(8,4,12,.7)` | Scrim behind a sheet |
| `rgba(8,5,14,.6)` | Backdrop behind a phone bottom sheet |
| `rgba(23,16,31,.85)` | Ground of the expansion badge on a phone cover |
| `rgba(23,16,31,.8)` | Ring of the status dot on a phone cover |
| `rgba(0,0,0,.6)` | Ground of the `By hand` cover flag |
| `rgba(34,24,47,.55)` | Ground of a child row in the inline family tree |
| `rgba(62,48,86,.55)` | Divider between phone rows |
| `#F2B33D` | Rank line of the stacked chart |
| The initials tile colours (§2.3) | A cover with no image |

### 2.3 Initials tiles

A cover with no image shows an initials tile: a 160 degree gradient with up to two initials.

- The initials are the first letters of up to two words of the shown name, in capitals.
- The initials are decorative. The cover is `aria-hidden`, and the name shows beside it.
- A tile has one of eight classes, `tile-0` to `tile-7`. Never set a tile colour with an inline
  `style`.
- A stable hash of the game name picks the class. Start at 0. For each character, take
  (hash × 31 + character code) modulo 360. The class number is the hash divided by 45, rounded down.
- An expansion uses the name of its base game, so a family shares one tile colour.
- The ratio below is for `rgba(255,255,255,.92)` initials on the lighter end of the gradient, which
  is the lowest ratio of the tile. `#fff` initials give a higher ratio on every tile.

| Class | From | To | Ratio |
|---|---|---|---|
| `tile-0` | `#A63030` | `#634D21` | 6.00 |
| `tile-1` | `#826B26` | `#486321` | 4.64 |
| `tile-2` | `#4F7B24` | `#21632C` | 4.52 |
| `tile-3` | `#257E3B` | `#21635E` | 4.58 |
| `tile-4` | `#247B7B` | `#213763` | 4.51 |
| `tile-5` | `#304EA6` | `#3D2163` | 6.71 |
| `tile-6` | `#6B30A6` | `#632158` | 7.10 |
| `tile-7` | `#A63089` | `#632127` | 5.46 |

### 2.4 Text pairs

Text may use only the pairs in this table and the initials tiles of §2.3. No other pair may carry
text. Every pair gives at least 4.5:1, so each one may carry text of any size. Ratios use the
WCAG 2.2 relative luminance formula. A translucent ground is mixed over the surface that the row
names.

| Text | Background | Ratio | Use |
|---|---|---|---|
| `--text` | `--bg` | 16.33 | Body text, phone rows |
| `--text` | `--s1` | 14.89 | Cards, panels, sheets, plain buttons |
| `--text` | `--s2` | 13.15 | Expansion cards, strip, active top tab, chart labels |
| `--text` | `#372A4D` | 11.53 | Expansion card on hover |
| `--text` | Child row ground over `--bg` | 15.57 | Inline family tree |
| `--text` | Top bar glass over white | 13.35 | Logo name |
| `--text` | `rgba(23,16,31,.85)` over white | 10.59 | Expansion badge on a phone cover |
| `--muted` | `--bg` | 8.47 | Secondary text, phone row line |
| `--muted` | `--s1` | 7.72 | Meta, inactive phone tab, hints |
| `--muted` | `--s2` | 6.82 | Strip, expansion card, `info` callout, `hand` chip, chart text |
| `--muted` | `#372A4D` | 5.98 | Expansion card on hover |
| `--muted` | Child row ground over `--bg` | 8.08 | Inline family tree |
| `--muted` | Top bar glass over white | 6.93 | Inactive top tab |
| `--accent` | `--bg` | 8.93 | Links, filter chip, back link |
| `--accent` | `--s1` | 8.14 | Expansion tag, active phone tab, folded details |
| `--accent` | `--s2` | 7.19 | Expansion tag on an expansion card |
| `--accent` | `#372A4D` | 6.31 | Expansion tag on hover |
| `--accent` | Child row ground over `--bg` | 8.51 | Inline family tree |
| `--accent` | `--fail` 14% over `--bg` | 7.11 | Link in a `fail` banner or callout |
| `--accent` | `--fail` 14% over `--s1` | 6.36 | Link in a `fail` callout in a panel or job card |
| `--accent` | `--stale` 12% over `--bg` | 7.17 | Link in a `warn` banner |
| `--on-accent` | `--accent` | 8.80 | Primary button, pressed state, filter count |
| `--fail` | `--bg` | 8.11 | Status word, danger button |
| `--fail` | `--s1` | 7.40 | Danger button, danger action, job status |
| `--fail` | `--s2` | 6.53 | Strip rollup |
| `--fail` | Child row ground over `--bg` | 7.73 | Status word |
| `--fail` | `--fail` 14% over `--bg` | 6.46 | `fail` banner and callout |
| `--fail` | `--fail` 14% over `--s1` | 5.78 | `fail` callout in a panel or job card |
| `--pend` | `--bg` | 10.37 | Status word |
| `--pend` | `--s1` | 9.45 | Status word in a sheet |
| `--pend` | `--s2` | 8.35 | Strip rollup |
| `--pend` | Child row ground over `--bg` | 9.88 | Status word |
| `--pend` | `--pend` 14% over `--bg` | 7.90 | `pend` callout |
| `--pend` | `--pend` 14% over `--s1` | 7.04 | `pend` callout in a panel |
| `--stale` | `--bg` | 10.24 | Status word |
| `--stale` | `--s1` | 9.34 | Job status |
| `--stale` | `--s2` | 8.25 | Strip rollup |
| `--stale` | Child row ground over `--bg` | 9.76 | Status word |
| `--stale` | `--stale` 12% over `--bg` | 8.22 | `warn` banner, `stale` callout |
| `--stale` | `--stale` 12% over `--s1` | 7.34 | `stale` callout in a panel or job card |
| `--ok` | `--bg` | 12.18 | Better mark on a phone |
| `--ok` | `--s1` | 11.10 | `updated today`, better mark, job status |
| `--ok` | `--s2` | 9.81 | Better value on a row in a panel |
| `--ok` | `--ok` 16% over `--bg` | 8.58 | `sent` chip on the page |
| `--ok` | `--ok` 16% over `--s1` | 7.65 | `sent` chip in a panel |
| `--ok` | `--ok` 16% over `--s2` | 6.71 | `sent` chip on a row |
| `#0B2236` | `--pend` | 9.04 | `pending` flag and chip |
| `#2A0B06` | `--fail` | 7.98 | `failed` flag and chip, solid danger button, Pulse badge |
| `#2A0B06` | `--stale` | 10.07 | `warn` Pulse badge |
| `#2B1A00` | `--stale` | 9.26 | `stale` flag and chip |
| `#fff` | `rgba(0,0,0,.6)` over white | 5.74 | `By hand` cover flag |

A disabled control shows with opacity, not with a colour pair. WCAG 1.4.3 exempts a disabled
control from contrast.

### 2.5 Non-text pairs

A part that is not text, and that carries meaning, gives at least 3:1.

| Part | Colour | Against | Ratio |
|---|---|---|---|
| Focus ring | `--accent` | `--bg` / `--s1` / `--s2` / `#372A4D` | 8.93 / 8.14 / 7.19 / 6.31 |
| Status dot, phone row | `--fail` / `--pend` / `--stale` | `--bg` ring | 8.11 / 10.37 / 10.24 |
| Status dot, expansion button | `--fail` / `--pend` / `--stale` | `--s1` | 7.40 / 9.45 / 9.34 |
| Status dot, strip and open expansion button | `--fail` / `--pend` / `--stale` | `--s2` | 6.53 / 8.35 / 8.25 |
| Status dot, phone cover | `--fail` / `--pend` / `--stale` | Its ring over white | 4.39 / 5.61 / 5.54 |
| Status dot, cover expansion badge | `--fail` / `--pend` / `--stale` | The badge ground over white | 5.26 / 6.73 / 6.64 |
| Failed and old-values card outline | `--fail` / `--stale` | `--bg` | 8.11 / 10.24 |
| Failed and old-values inset ring | `--fail` / `--stale` | `--s2` | 6.53 / 8.25 |
| Pressed state of a toggle | `--accent` fill | Unpressed `--bg` / `--s1` / `--s2` | 8.93 / 8.14 / 7.19 |
| Job ring | `--ok` / `--stale` / `--fail` / `--accent` | `--s1` | 11.10 / 9.34 / 7.40 / 8.14 |
| Ring of an `off` or `none` job | `--muted` | `--s1` | 7.72 |
| Chart lines: rating, ratings, rank | `--accent` / `--pend` / `#F2B33D` | `--s2` | 7.19 / 8.35 / 8.05 |
| Chart line: weight, at 70% | `--muted` | `--s2` | 4.11 |
| Chart guide line | `--text` | `--s2` | 13.15 |

`--line` gives 1.56:1 on `--bg`, 1.42:1 on `--s1` and 1.26:1 on `--s2`. It is a divider only.

- `--line` is never the only cue that marks a control or its state.
- No control relies on its border alone to be found.
- Every field has a visible label and an `--accent` border on focus.

## 3. Typography

| Token | Value | Use |
|---|---|---|
| `--font` | `'Space Grotesk', system-ui, 'Segoe UI', sans-serif` | All text, controls included |

- Weights: 400, 500, 600 and 700.
- Base: 15px with a line height of 1.5.
- The app serves the Space Grotesk files for the four weights from `frontend/public/`. It makes no
  request to a font service.
- Controls inherit the font.
- Use tabular figures (`font-variant-numeric: tabular-nums`) in the snapshot table and the chart
  readout.
- The sizes below are rules, not tokens.
- A `—` in a cell means that the layout has no such role.

| Role | Desktop | Phone | Weight |
|---|---|---|---|
| Visible page heading (game name) | 40px, 30px at 860px or less | 22px | 700 |
| State heading | 26px | 21px | 700 |
| App name | 20px | — | 700 |
| Title line of a phone tab page | — | 22px | 700 |
| Family band, expansion group and sheet heading | 18px | 18px | 700 |
| Panel and section heading | 22px | 17px | 700 |
| Back bar title | — | 15px | 700 |
| Card title | 17px, line height 1.25 | — | 700 |
| Expansion card title | 15px | — | 700 |
| Body text | 15px | 15px | 400 |
| Pill button | 15px | 15px | 500, primary 700 |
| Small pill button | 13px | 13px | 500, primary 700 |
| Top tab | 15px, 12px at 860px or less | — | 600 |
| Bottom tab label | — | 11px | 600 |
| Segmented switch | 15px | 13px | 600 |
| Meta line | 13px | — | 400, weight level name 600 |
| Expansion count on a strip | 13px | — | 600 |
| Strip rollup, chip, cover flag | 12px | 12px | 700 |
| Pulse badge | 12px | 11px | 700 |
| Type label (`Base game`, `Expansion`) | 11px, uppercase, `.08em` tracking | 11px | 700 |
| Banner | 15px | 13px | 500, phone 600 |
| Callout | 15px | 13.5px | 500 |
| Phone row title | — | 15px | 600 |
| Phone row line | — | 12.5px | 400, level and status word 600 to 700 |
| Phone cover title | — | 12.5px | 600 |
| Phone cover line | — | 11.5px | 400 |
| Expansion button | — | 13px | 700 |
| Cover expansion badge | — | 12px | 700 |
| Filter chip | — | 13px | 600 |
| Filter option | — | 14px | 600 |
| Filter group label | — | 11.5px, uppercase, `.08em` tracking | 700 |
| Expansion group heading in a phone list | — | 12px, uppercase, `.06em` tracking | 700 |
| Stat tile label | — | 10.5px, uppercase, `.06em` tracking | 700 |
| Stat tile value | — | 19px | 700 |
| Stat tile sub line | — | 11.5px | 400 |
| Action in the actions menu | — | 16px, sub line 12.5px | 600, sub line 400 |
| Folded details summary | — | 14px | 600 |
| Job card status word | — | 14px | 700 |
| Job card lines | — | 13px, description 12.5px | 400 |
| Count and freshness lines | 15px | 12.5px | 400 |
| Snapshot table | 14px | 13px | 400, headings 500 |
| Change mark | 12px | 12px | 700 |
| Chart readout | 14px | 13px | 400, values 600 |
| Chart labels | 12px to 13px | 12px to 13px | 400, values 600 |

## 4. Layout, Spacing and Breakpoints

### 4.1 Tabs and pages

- There are four tabs, in this order: `Shelf`, `Find`, `Pulse`, `Charts`.
- The game page has its own address, `#/game/{id}`.
- While the game page shows, the Shelf tab carries `aria-current="page"`.
- Tab pages have no visible page heading.
- Each tab page has a visually hidden `h1` (the `sr` class): `Shelf`, `Find a game`, `Pulse`,
  `Charts`.
- The game page shows the game's name as a visible `h1`, on both layouts.
- The line under the name holds the year and the play time, such as `2010 • 30 min`. A part with no value is
  left out with its separator.
- The game page starts with a `← Shelf` link on the desktop and with the back bar (§6.25) on a phone.

### 4.2 Desktop layout

- Content is centred, with a maximum width of 1240px and 20px side padding.
- The top bar is sticky and 68px high.
- The cover grid uses columns of `minmax(210px, 1fr)`, with gaps of 22px by 18px.
- The list is one column with an 8px gap.
- Each tab page starts with a muted line in place of a heading:
  - Shelf: the freshness line `BGG values from {time} · next refresh {time}`. With no refresh
    scheduled, the second part is `next refresh not scheduled`. With no run yet, the line is the
    job status word of §6.27.
  - Find: `Search BGG and add in one tap. Not on BGG? Add it by hand below.`
  - Pulse: `Is Box Dragon in step with BGG? Times in UTC.`
  - Charts: `How BGG sees your collection, from the nightly refresh.`, then the freshness line.
- A banner (§6.10) follows that line.
- The Shelf controls are two wrapping rows with an 8px gap:
  - the search box `Search your shelf`, a pill-shaped sort select, the selects for players, play
    time and source, and the `Covers` / `List` switch;
  - the `Base games` / `Families` / `Expansions` switch and the five weight level buttons.
- Sort choices: `Name A–Z`, `Highest rating`, `Heaviest`, `Recently added`, `Problems first`.
- Filter choices: `Any players` and `{n} players`; `Any length` and `≤ {n} min`; `All sources`,
  `From BGG`, `By hand`, `Needs attention`.
- The count line reads `{n} base games · {n} expansions`, and ends with `match` while a filter is on.
  With expansions only it reads `{n} of {total} expansions`.
- A count of one takes the singular: `1 base game`, `1 expansion`.

### 4.3 Narrow desktop, 860px wide or less

This is an adjustment of the desktop layout, not a third layout.

- The tabs move to a fixed bottom bar.
- The active tab on that bar has the shape mark of the phone bottom bar (§6.28), as well as its
  colour and `aria-current="page"`.
- The top bar has a solid `--bg` ground and no blur.
- The cover grid has two columns with a 12px gap.
- Panels, the family band and the top block of the game page stack to one column.
- Forms have one column.

### 4.4 Phone layout, 600px wide or less

- It is its own layout, with the same data and actions as the desktop. It shares only the colours
  and fonts.
- A 58px bottom tab bar replaces the top bar.
- Side padding is 14px.
- Covers show three across.
- The Shelf opens in the list, unless the owner saved another phone view.
- A change across the breakpoint closes any open sheet.
- Pulse and Charts start with a title line (`mtitle`) that names the page: `Pulse` with
  `Times in UTC`, and `Charts` with `Updated {time}`. The line is not a heading element.
- On the Shelf, the count line (`{n} games · {n} expansions`) and the freshness line sit at the end
  of the list. A count of one takes the singular: `1 game`, `1 expansion`.

### 4.5 Spacing

These values are rules, not tokens.

| Use | Desktop | Phone |
|---|---|---|
| Page side padding | 20px | 14px |
| Pill button padding | 8px 16px, small 4px 12px | Same |
| Controls gap | 8px | 6px to 8px |
| Chip and cover flag padding | 2px 10px and 3px 10px | Same |
| Card body padding and gap | 12px 16px 16px, gap 6px | — |
| Expansion card body padding and gap | 10px 14px 14px, gap 4px | — |
| Expansion strip padding and gap | 10px 12px, gap 6px | — |
| Gap between cards | 22px by 18px, 12px at 860px or less | Covers 14px by 10px |
| Family band padding | 16px 18px 18px | — |
| Base card to expansion row | 26px | — |
| Gap in the expansion row | 14px | — |
| Phone row padding and gap | — | 8px 14px, gap 10px to 12px |
| Panel padding | 22px | 14px |
| Gap between panels | 18px | 12px |
| Section gap | 24px to 28px | 22px |
| State box padding | 48px 28px | 32px 20px |
| Banner padding | 12px 18px | 8px 12px |
| Callout padding | 12px 16px | 10px 12px |
| Sheet padding | 24px | 20px 16px |
| Bottom sheet footer padding and gap | — | 10px 16px 14px, gap 10px |
| Form field padding and gap | 10px 14px, gap 12px | 10px 14px, gap 10px |
| Table cell padding | 8px 10px | 7px 6px |

### 4.6 Forms

- A form has two columns on the desktop and in a phone bottom sheet (§6.21).
- Elsewhere it has one column at 860px or less, the phone edit sheet included.
- A field that needs the full width spans both columns.
- Every input has a visible label, in `--muted`, above the field.
- A field is `--s2` with a 1.5px `--line` border, `--r-m` corners and a height of at least 44px.
- Numeric inputs set `min` and `max` where the domain has a bound.
- A form error is a line across the full width, in `--fail`, with `role="alert"`.
- The fields of a game added by hand are `Name`, `Year`, `Play time (min)`, `Min players`,
  `Max players` and `Weight (1–5)`. A missing name shows `Name is required.`

## 5. Shapes and Elevation

Every radius and every shadow is a token in `:root`.

| Token | Value | Use |
|---|---|---|
| `--r-l` | `22px` | Cards, panels, family band, sheets, top corners of a bottom sheet, state boxes |
| `--r-m` | `14px` | Expansion cards, list rows, callouts, banners, inputs, charts, phone panels, value tables, job cards |
| `--pill` | `999px` | Buttons, chips, flags, badges, search, segmented switch, bars |
| `--r-s` | `12px` | Phone banner and phone cover |
| `--r-xs` | `10px` | Cover of a phone row |
| `--r-2xs` | `8px` | Mini cover, small thumbnail, skeleton line |
| `--r-3xs` | `6px` | Image inside a mini cover |
| `--r-4xs` | `4px` | Grab handle |
| `--r-5xs` | `3px` | Weight pip bar of the reference design. No component in §6 uses it |
| `--r-wrap` | `18px` | Segmented switch when it wraps at 860px or less |
| `--r-round` | `50%` | Status dots and job rings |

The tokens other than `--r-l`, `--r-m` and `--pill` exist because the reference design draws these
radii and `coding-standards-frontend.md` §4 requires every radius from `:root`.

| Token | Value | Use and reason |
|---|---|---|
| `--shadow-stack` | `8px -8px 0 -2px #3A2C50, 16px -16px 0 -5px #2B2040` | Boxes stacked behind a base game with expansions |
| `--shadow-stack-narrow` | `6px -6px 0 -2px #3A2C50, 12px -12px 0 -4px #2B2040` | The same boxes at 860px or less |
| `--shadow-ring-fail` | `inset 0 0 0 2px var(--fail)` | Failed expansion card |
| `--shadow-ring-stale` | `inset 0 0 0 2px var(--stale)` | Old-values expansion card |

The shadow tokens exist because `coding-standards-frontend.md` §4 requires every shadow from
`:root`.

- Cards have no drop shadow. The only drop shadow is the stacked boxes.
- The two inset rings mark status. They are not elevation.
- A card has a 1.5px border that is transparent until hover.
- Hover shows the border in `--line` and lifts the card by 2px.
- An expansion card has a cut top-right corner of 24px, with an `--accent` triangle.

## 6. Components

Text in a component uses only the pairs of §2. The class named in each subsection is the class of
the reference design. Rename a class only through this document.

Desktop components

### 6.1 Pill button (`pill`)

- Parts: a pill shape with a label, and an optional icon.
- Forms:
  - plain (`pill`): `--s1` ground, 1.5px `--line` border;
  - primary (`pill primary`): `--accent` ground, `--on-accent` text, weight 700;
  - danger (`pill danger`): `--fail` text and border, no ground;
  - solid danger (`pill danger solid`): `--fail` ground, `#2A0B06` text;
  - small (`pill sm`): 13px text.
- Height: at least 44px. A small button is at least 34px, with a 44px hit area on a phone (§7.2).
- States:
  - pressed (`aria-pressed="true"`): `--accent` ground and `--on-accent` text;
  - disabled: opacity .4;
  - loading: an `-ing` label that ends with `…`, such as `Saving…`, and the button is disabled. It
    recovers when the action fails.
- Rules:
  - Use one primary button in each view or sheet.
  - Use the solid danger form only to confirm a removal.
  - An action that repeats on each row of a list, such as `Add` on each known expansion, is not
    primary.

### 6.2 Base game card (`card base`)

- Parts:
  - the cover: an image, or an initials tile (§2.3), with a cover flag (§6.7);
  - the `Base game` type label (`basetag`) when the game has expansions;
  - the name;
  - the facts line: year · players · play time, such as `{min}–{max} pl` and `{n} min`;
  - the rating line: `★ {rating} · {count}`, and `· updated today` in `--ok` when the values
    changed today;
  - the weight level name;
  - the stacked boxes and the expansion strip (§6.3) when the game has expansions.
- States:
  - failed (`card fail`): a solid `--fail` border;
  - old values (`card stale`): a dashed `--stale` border;
  - hover: §5.
- List form: a row with a 72px cover, the name, and the metric blocks on one line with a `•` between
  blocks. The type label sits under the name. The cover has no flag, and a chip shows the status.
- Rules:
  - The card is one link to the game page.
  - A fact with no value is left out.
  - The `title` of the weight level is `BGG weight {w} / 5 · {level} ({range})`.
  - A card shows no rank.

### 6.3 Expansion strip (`xstrip`)

- Parts:
  - up to five mini covers (`mini`, 30px), each with a status dot when it has a problem;
  - the count `{n} expansion` or `{n} expansions`;
  - the rollup, such as `1 failed · 1 pending`, with `old values` for stale ones;
  - the `Show` small pill with `aria-expanded`.
- States: with no problem there is no rollup.
- Rules:
  - The rollup lists failed, then pending, then old values. It leaves out a part with no count.
  - The rollup takes the colour of the worst status.
  - The `title` of a mini cover is the name, and the status word after a `·` when it has a problem.
  - The mini covers are `aria-hidden`. The rollup gives their status in words.
  - `Show` opens the family band in place, and focus stays on the control.

### 6.4 Expansion card (`xcard`)

- Parts:
  - a smaller cover (16:10) with a cover flag;
  - the cut corner;
  - the `Expansion` tag with the puzzle icon (`xtag`);
  - the short name, without the base game name before it;
  - `for {base game}`, or `Base game not on your shelf`;
  - the rating and the weight level name.
- States:
  - failed: `--shadow-ring-fail`;
  - old values: `--shadow-ring-stale`;
  - hover: `#372A4D` ground;
  - dimmed (`dim`): the expansion does not match the filters. Only the cover image or tile dims, to
    opacity .45. The cover flag and all text keep full opacity.
- List form: a row with a 52px cover, a 3px `--accent` left border, a 40px indent and no cut corner.
  A chip shows the status.
- Rules:
  - The card is one link to the expansion's game page.
  - Expansions listed on their own are grouped under their base game. A group heading holds
    `for`, the base game name as a link, and `{shown} of {total}`.
  - The last group is `Base game not on your shelf`.

### 6.5 Family band (`family`)

- Parts:
  - a heading with the base game name and `base game + {n} expansion` or `expansions`;
  - the `Hide expansions` small pill;
  - the base game card (230px wide) beside a row of expansion cards with a 3px `--accent` rule.
- States: open in place of the base game card, across the full grid width. In the list form, the
  cards stack and have no rule.
- Rules:
  - The band is a section with `aria-label="{name} and its expansions"`.
  - In the `Families` mode every family is open and there is no `Hide expansions` button.
  - A family opens by itself when a filter matches an expansion and not the base game.

### 6.6 Chip (`chip`)

- Parts: a small pill with one status word.
- Forms:

| Class | Ground and text | Words |
|---|---|---|
| `chip pending` | `--pend`, `#0B2236` | `Pending` |
| `chip failed` | `--fail`, `#2A0B06` | `Failed` |
| `chip stale` | `--stale`, `#2B1A00` | `Old values`; `Stale` in the desktop needs-attention list |
| `chip sent` | `--ok` at 16%, `--ok` | `Sent`, `Added`, `On your shelf`; `On shelf` on a phone |
| `chip hand` | `--s2`, `--muted` | `By hand` |

- States: none. A chip is not a control.
- Rules:
  - The game page shows one status chip: `Sent`, `Pending`, `Failed` or `By hand`.
  - A Yours value shows its own chip: `Pending` while its change waits to be sent. A sent value shows no chip.
  - An expansion's desktop game page uses `chip hand` as a link: `Expansion of {base game}`.

### 6.7 Cover flag (`flag`)

- Parts: a pill at the top left of a cover, 10px from each edge.
- States:
  - `Failed` (`flag failed`): `--fail`, `#2A0B06`;
  - `Pending` (`flag pending`): `--pend`, `#0B2236`;
  - `Old values` (`flag stale`): `--stale`, `#2B1A00`;
  - `By hand` (`flag hand`): `rgba(0,0,0,.6)`, `#fff`.
- Rules:
  - A cover shows one flag. Failed wins over pending, then old values, then by hand.
  - A sent BGG game with fresh values has no flag.
  - A screen reader gets the status: put it in the card's accessible name or in visually hidden
    text. The flag inside an `aria-hidden` cover is not enough.

### 6.8 Segmented switch (`seg`)

- Parts: an `--s2` track with `--pill` corners and one button for each choice.
- States: the pressed button is `--accent` with `--on-accent`. The others are `--muted`.
- Phone form of the metric switch (`mseg`): separate pills with a `--line` border, in one row that
  scrolls sideways.
- Rules:
  - The group has `role="group"` and an `aria-label`. Each button has `aria-pressed`.
  - Uses: `View` (`Covers`, `List`), `Show` (`Base games`, `Families`, `Expansions`) and `Metric`
    (`All`, `Rating`, `Weight`, `Ratings`, `Rank`).
  - `All` is the default metric.
  - A metric with no value in any snapshot is left out. An expansion has no `Rank`.
  - The `Metric` switch is hidden when the game has fewer than two snapshots.

### 6.9 Panel (`panel`)

- Parts: an `--s1` box with `--r-l` corners and 22px padding, with a heading and its content.
- States: none.
- Rules:
  - A panel groups one subject, such as `History` or `Expansions`.
  - Two panels sit side by side on the desktop and stack at 860px or less.

### 6.10 Banner (`banner`)

- Parts: a box with `--r-m` corners, a 1.5px border, one message, and an optional link.
- States:
  - `banner fail`: `--fail` text and border on the `--fail` tint;
  - `banner warn`: `--stale` text and border on the `--stale` tint.
- Rules:
  - The banner is for BGG not configured, BGG unreachable and a job that missed its run (§6.36).
  - One banner shows at a time.
  - After an add or a remove no banner and no toast shows. The game appears with `Pending` or leaves
    the collection at once.

### 6.11 Callout (`callout`)

- Parts: a box with `--r-m` corners and one message, with an optional link or an optional row of `pill sm`
  action buttons (`acts`). It sits with the content that it is about.
- States:
  - `callout fail`: `--fail` on the `--fail` tint;
  - `callout pend`: `--pend` on the `--pend` tint;
  - `callout stale`: `--stale` on the `--stale` tint;
  - `callout info`: `--muted` on `--s2`.
- Rules:
  - A callout that answers a user action, such as a refused add, has `role="alert"`. It shows the
    message of the server.
  - The game page shows one status callout. Failed wins over pending, then old values. The order is: a failed
    add, a failed value, a pending add, the values that wait for BGG, then old values.
  - A callout of an owner value has `role="status"` and the `acts` row:
    - failed send: `Your {value} was not sent to BGG. Box Dragon tries again by itself.`, with `Retry now`
      and `Cancel send`. On a phone: `{Value} not sent. Box Dragon retries.`;
    - failed clear: `Your {value} was not cleared on BGG. Box Dragon tries again by itself.`, with `Retry now`
      and `Cancel clear`. On a phone: `{Value} not cleared. Box Dragon retries.`;
    - values that wait while BGG is unreachable: `{n} changes wait to be sent to BGG. BGG is unreachable, so
      they wait and retry. Nothing is lost.` (for one: `1 change waits to be sent to BGG. BGG is unreachable, so
      it waits and retries. Nothing is lost.`). On a phone: `{n} changes wait for BGG. Nothing is lost.`
      This callout has no buttons.
    - When a Retry now or Cancel is refused, a `role="alert"` `callout fail` under it says
      `The change was not retried.` or `The change was not cancelled.`, then
      `Check that the app is running, then try again.`
    - A Cancel send or Cancel clear of an age vote is refused when BGG already has part of the clear. The same alert
      then says `The change was not cancelled. BGG already has part of it, so it will be sent again by itself.`
  - A button of `acts` that finishes its action leaves the page. Focus moves to the value control of the same
    value, else to its add control, else to the `Yours` heading.
  - With BGG search off, the known expansions show a `stale` callout:
    `BGG search is off, so known expansions cannot be read.`
  - A search with no result shows an `info` callout: `No BGG game matches “{query}”.`

### 6.12 Sheet, edit and confirm (`scrim`, `modal`)

- Parts: a scrim, a box with a heading, the body, and the actions. The box is `--s1` with a 1.5px
  `--line` border and `--r-l` corners.
- On the desktop the sheet is centred, at most 620px wide and 90vh high, and it scrolls.
- On a phone the sheet rises from the bottom, at full width and at most 88vh high.
- A sheet of a pending or failed value opens with the callout of §6.21 above its value. Its texts differ from
  those of the page callout: see §6.21.
- Edit sheet:
  - `role="dialog"`, `aria-modal="true"`, labelled by its heading `Edit {name}`;
  - the form of §4.6;
  - actions: `Save` (primary), then `Cancel`.
- Confirm sheet:
  - `role="alertdialog"`, `aria-modal="true"`, labelled by its heading `Remove {name}?`;
  - the body says what else goes and whether BGG changes: `Its {n} expansions go too.`, then
    `It is also removed from your BGG collection. You cannot add it again until that remove is done.`
    or `This cannot be undone.`;
  - when the game is added by hand or its add to BGG failed, and one of its expansions is on BGG, the
    body also says `Its BGG expansions are also removed from your BGG collection.`, before
    `This cannot be undone.`;
  - actions: `Remove` (solid danger), then `Keep it`.
- Rating sheet:
  - `role="dialog"`, `aria-modal="true"`, heading `Your rating`;
  - the value with `out of 10`, then the group `Whole number` (1 to 10), then the `+ ½` toggle, which is not offered at 10;
  - the value reads `Pick a number` until a whole number is picked, when the game has no rating;
  - actions: `Save` (primary), `Cancel`, and `Clear rating` at the far end of the row. `Clear rating` shows only when the game has a rating. A clear has no confirm step.
- Weight sheet:
  - `role="dialog"`, `aria-modal="true"`, heading `Your weight vote`;
  - the group `Your weight vote` with five buttons, `1 · Apprentice` to `5 · Grandmaster`, and `aria-pressed` on the picked one;
  - actions: `Save` (primary, disabled until a level is picked), `Cancel`, and `Clear vote` at the far end of the row. `Clear vote` shows only when the game has a weight vote. A clear has no confirm step.
- Age sheet:
  - `role="dialog"`, `aria-modal="true"`, heading `Your age vote`;
  - the label `Age, and up` over the group `Age` with twelve buttons, `2`, `3`, `4`, `5`, `6`, `8`, `10`, `12`, `14`, `16`, `18` and `21`, and `aria-pressed` on the picked one;
  - when the box age is known, the note `The box says {n}+` (no full stop) under the group;
  - actions: `Save` (primary, disabled until an age is picked), `Cancel`, and `Clear vote` at the far end of the row. `Clear vote` shows only when the game has an age vote. A clear has no confirm step;
  - a maximum age is neither shown nor edited.
- States: idle, saving (`Saving…`), clearing (`Clearing…`), removing (`Removing…`) and error (the form error line).
- Rules:
  - `Escape`, `Cancel` and `Keep it` close the sheet without a change.
  - A click on the scrim or backdrop does not close a sheet that holds a form.
  - Focus follows §7.2.

### 6.13 Tab bar (`nav`, `tabs`, `tab`, `badge`)

- Parts of the top bar: the logo and `Box Dragon` as a link to the Shelf, then the four tabs. Each
  tab has a line icon and a label.
- States:
  - active tab: `--s2` ground, `--text`, `aria-current="page"`;
  - other tabs: `--muted`.
- Pulse badge:
  - the count of open problems on the Pulse tab;
  - `--fail` when any item failed, else `--stale` (`badge warn`);
  - `title="{n} items need attention"`.
- Rules:
  - Open problems are the failed, pending and old-values games, and the failed, stale or
    unscheduled jobs while BGG is configured.
  - With no open problem there is no badge.
  - At 860px or less the tabs form a bottom bar (§4.3). Its active tab also has the shape mark of
    §6.28.
  - The bottom bar of the phone layout is §6.28.

### 6.14 Stacked history chart, All (`stack`)

- Parts:
  - one short row for each metric, on one shared time axis, in the order rating, ratings, rank,
    weight;
  - for each row: a line sample, the metric name, `{first} → {last}`, and `· no change` for a flat
    row;
  - a dashed `--line` grid line at each snapshot, and the first and last date;
  - a `--text` guide line at the selected snapshot;
  - a readout: the date, `Added` on the first snapshot, and each metric value of that snapshot.
- Metric lines:

| Metric | Line |
|---|---|
| Rating | `--accent`, solid, 3 |
| Ratings | `--pend`, dash `7 5`, 2.5 |
| Rank | `#F2B33D`, dotted `1 6`, 3.5, upside down so that up is better |
| Weight | `--muted`, solid, 1.5, at 70% |

- Points are `--s2` circles with a 2px ring in the line colour.
- Geometry: below 560px of chart width, the row label sits above the row. From 560px, it sits in a
  column on the left.
- Each row has its own scale. The smallest span of a row is 0.5 for rating and weight, the larger
  of 500 and 5% for ratings, and the larger of 20 and 10% for rank.
- States:
  - the latest snapshot is selected first;
  - a row that has no point to draw shows `{Metric} · no value from BGG`;
  - with one snapshot, the `info` callout
    `No changes from BGG since this game was added. The charts show after the first change.` shows in
    place of the charts.
- Rules:
  - The chart has `role="img"`, `tabindex="0"` and
    `aria-label="All metrics over time for {name}. Use the left and right arrow keys to move between snapshots."`
  - The readout has `aria-live="polite"`.
  - The left and right arrow keys move to the snapshot before and after.
  - A click or a pointer move picks the nearest snapshot.
  - The values use the formats of the History section (§6.16).

### 6.15 One-metric chart (`chart`)

- Parts: an `--accent` line of 3, a point at each snapshot, the highest and lowest value, the first
  and last date, and two dashed `--line` guides, on `--s2`.
- Points are `--bg` circles with an `--accent` ring. Each has a `<title>` of `{date}: {value}`.
- States:
  - fewer than two values: the muted line `No values for this metric.`;
  - one snapshot: the `info` callout of §6.14.
- Rules:
  - The chart has `role="img"` and `aria-label="{metric} from {first} to {last}"`.
  - The rank chart is upside down, so that up is better.
  - The charts always show all snapshots.
  - The labels are 12px to 13px at every width. The plot scales with its panel, and the labels do
    not scale with it.

### 6.16 Snapshot table (`hist`)

- Parts: the columns `Date`, a status column with an empty heading, `Rating`, `Weight`, `Ratings`
  and `Rank`. Rows have a 1px `--line` divider. Headings are `--muted`.
- Alignment: `Date` and the status column are left-aligned. The value columns are right-aligned.
  Figures are tabular.
- A metric with no value in any snapshot has no column. An expansion has no `Rank` column.
- A change mark (`mk`) sits after its value with a 4px margin.
- States:
  - loading: `Loading history…` in `--muted`, with no spinner;
  - error: `Could not load the history for this game. Check that the app is running, then try again.`
    with a `Try again` small pill;
  - no snapshots: an `info` callout
    `No history for this game yet. A snapshot is saved the next time a refresh from BGG changes its rating, weight, rating count or rank.`;
  - long history: the newest 10 rows and a `Show all {n} snapshots` small pill. The button adds the
    other rows in place and then leaves.

History rules, for the `History` section of the game page:

| Subject | Rule |
|---|---|
| Which games | Only a game that came from BGG has the section |
| Order | The table is newest first |
| First snapshot | Its status cell holds `Added` as a `sent` chip |
| Date | `2026-12-03` |
| Rating and weight | One decimal, in the table, the charts and the readout |
| Rating count | The compact form of §7.1, such as `52.9k` |
| Rank | `#123` everywhere |
| No rank | `Not ranked` in `--muted` |
| Rating mark | `+0.1` or `−0.1` (minus sign U+2212) |
| Rank mark | `▲ 3` when the rank number went down (better), `▼ 3` when it went up (worse) |
| Weight mark | `+0.1` or `−0.1`, compared at one decimal |
| Rating count mark | `+` or `−` and the difference in the compact form of §7.1, such as `+37` or `+1.9k` |
| Mark `title` | Such as `Up 0.1 from the snapshot before` and `Down 1 place from the snapshot before` |
| Mark colour | Better is `--ok`, worse is `--fail`. The weight and rating count marks are neutral, in `--muted`: a change there is not better or worse |
| No mark | The same value at the shown precision, the first snapshot, a missing value, or the first ranked snapshot after `Not ranked` |
| BGG unavailable | The section does not change. The snapshots are stored values |

Phone components

### 6.17 Search header (`mtop`, `msearch`, `mscope`)

- Parts:
  - the search box as the header: a 42px pill with a search icon;
  - the Sort and filter icon button (`ibtn`), with a count badge of `--accent` and `--on-accent`;
  - the scope tabs `Games` and `Expansions`, each with its count;
  - the list or covers icon button.
- States:
  - the search box shows an `--accent` border on focus;
  - the active scope tab is `--text` with an `--accent` underline and `aria-pressed="true"`;
  - with no active filter there is no count badge.
- Copy: placeholder `Search {n} games`, or `Search your shelf` before the games load.
- Labels: the input is `Search your shelf`. The button is `Sort and filter` or
  `Sort and filter, {n} on`, with `aria-haspopup="dialog"`. The scope group is `Show`. The view
  button is `Show covers` or `Show list`.
- Rules:
  - The header is sticky.
  - The count is the number of active filters: players, play time, source and each weight level.
  - On Find the header is the search box only, with `Search BGG` or `BGG search is off`.

### 6.18 List row with status dot (`mrow`, `mdot`)

- Parts:
  - a row about 64px high, with a 48px cover, the title and one text line;
  - the line: the status word when there is a problem, then the `Expansion` tag with the puzzle
    icon for an expansion in `Games`, the weight level name and `★ {rating}`, with `·` between parts;
  - the status dot (`mdot`): 14px, with a `--bg` ring, at the top right of the cover;
  - for a base game with expansions, the expansion button (`mx`): the puzzle icon, the count, a dot
    in the worst status of the expansions, and a chevron.
- States:
  - failed, pending and old values: the dot, and `Failed`, `Pending` or `Old values` first in the
    line, in the status colour;
  - by hand: no dot and no word;
  - expansion button open: `--accent` border, `--s2` ground, and the chevron turns.
- Rules:
  - The row is a link to the game page. Title and line are cut with an ellipsis.
  - The status dot has `role="img"` and an `aria-label` with the status word.
  - The expansion button has `aria-expanded` and an `aria-label`:
    `{n} expansions`, or `{n} expansions, {k} with a problem`.
  - The dot on the expansion button shows its status by colour only. This is an exception to §7.2.
    The dot is a pointer, and the rows of the family that the button opens show the status words.
  - A value that is missing is left out.

### 6.19 Inline family tree (`mkid`)

- Parts: child rows under the base game row, indented 56px, with a `--line` tree rule and 36px
  covers.
- States:
  - the rule of the last child ends at the middle of its row;
  - a child with a problem shows the dot and the status word of §6.18;
  - a child that does not match the filters dims its cover image or tile only, to opacity .45. The
    status dot and all text keep full opacity.
- Rules:
  - The expansion button of the base game row opens and closes the tree.
  - A tree opens by itself when a filter matches an expansion and not the base game.
  - `Open every family` in the Sort and filter sheet opens all trees.

### 6.20 Family sheet

- Parts: a bottom sheet (§6.21) with the base game name as its title, the base game row, and its
  child rows (§6.19).
- States: as the rows in §6.18 and §6.19. It has no footer and no expansion button.
- Rules:
  - The expansion badge (`mgx`) on a phone cover opens it.
  - The badge holds the puzzle icon, the count, and a dot in the worst status. Its `aria-label` is
    `{n} expansions`.
  - The dot on the badge shows its status by colour only. This is an exception to §7.2. The dot is a
    pointer, and the family sheet that the badge opens shows the status words.

Phone covers (`mgc`):
- A cover is square, with the title under it in at most two lines.
- Under the title: the status word in the status colour when there is a problem, else the weight
  level name.
- A cover with a problem also shows the status dot.

### 6.21 Bottom sheet (`msheet`)

- Parts: a backdrop, a grab handle (40 by 4px, `--line`), a title, a close button, a scrolling body,
  and a footer with the actions.
- Shape: `--s1`, `--r-l` top corners, a 1.5px `--line` top border, at most 88vh high.
- States: open and closed. A long body scrolls. A sheet with no action has no footer.
- Rules:
  - `role="dialog"`, `aria-modal="true"`, labelled by its title.
  - A sheet of a pending or failed value opens with a callout above the value: `Not sent yet. It waits and
    retries.` with `Cancel send`, or `Not sent. Box Dragon tries again by itself.` with `Retry now` and
    `Cancel send`. On a phone the texts are `Not sent yet. It retries.` and `Not sent. Box Dragon retries.`
  - The close button has `aria-label="Close"`.
  - The primary action fills the footer row.
  - The phone rating sheet has the footer `Clear rating`, then `Save`. Its close button is Cancel.
  - The phone weight sheet has the footer `Clear vote`, then `Save`. Its close button is Cancel.
  - The phone age sheet has the footer `Clear vote`, then `Save`. Its close button is Cancel.
  - The close button, `Escape` and the backdrop close the sheet. A sheet with a form is the
    exception for the backdrop (§6.12).
  - The sheet for a game added by hand has the title `Add by hand` and the action `Add to shelf`.

### 6.22 Filter options (`opt`)

- Parts: groups with an uppercase label (`mlab`), and tap targets in a wrapping row.
- Groups:

| Group | Options |
|---|---|
| `Sort` | `Name`, `Rating`, `Weight`, `Newest`, `Problems` |
| `Players` | `Any`, `1` to `6` |
| `Play time` | `Any`, `≤ 30`, `≤ 45`, `≤ 60`, `≤ 90`, `≤ 120` |
| `Weight` | The five weight level names |
| `Source` | `All`, `From BGG`, `By hand`, `Problems` |
| `View` | `List`, `Covers`, `Open every family` |

- States: unpressed is a `--line` border with no ground. Pressed is `--accent` with `--on-accent`
  and `aria-pressed="true"`.
- Footer: `Clear`, disabled when no filter is set, and the primary `Show {n} games` or
  `Show {n} expansions`. The count is live.
- Rules:
  - Each group has `role="group"` and an `aria-label`.
  - The options sit in the bottom sheet `Sort and filter`.
  - Weight levels can be pressed together. The other filter groups take one choice.

### 6.23 Removable filter chip and Clear all (`mchip`)

- Parts: an `--accent` outline pill with the filter name and a close icon, and `Clear all` in
  `--muted` with a `--line` border.
- States: the row shows only while a filter is set. It scrolls sideways.
- Copy: `{n} players`, `≤ {n} min`, `From BGG`, `By hand`, `Needs attention`, or the weight level
  name.
- Rules:
  - A tap on a chip removes that filter. Its `aria-label` is `Remove filter {label}`.
  - `Clear all` removes every filter. The search text and the sort stay.

### 6.24 Value table (`ht`)

- Parts: a `--s1` section with `--r-m` corners and the heading `BGG`, with one table under it.
  Each column has a heading in `--muted` and a value cell with a note under the value.
- Cells:

| Heading | Value | Note |
|---|---|---|
| `Rating` | `{rating}` | `{count} ratings`, and `· updated today` on the desktop when the rating changed today |
| `Weight` | The weight figure | The level name |
| `Player count` | `Best with {counts}`, such as `Best with 4, 5` or `Best with 8+` | `The box says {min}–{max}` |
| `Age` | `{age} and up` | `The box says {age}+` |

- Layout: on the desktop one row of columns. On a phone the cells run in rows of two, each row with its
  own headings.
- States:
  - A cell with no BGG votes reads `No BGG votes yet` in `--muted`, and its box note still shows.
  - A rating or weight cell with no value is left out with its heading, and the table has fewer columns.
  - A box note with no box value is left out.
  - A game added by hand has no table.
- Rules: the `Weight` cell has the `title` of §6.2.

#### Yours table

- Parts: a second `ht` section under the BGG table, with the heading `Yours` and the same columns. It has no notes.
  The Rating, Weight and Age cells have a control and a chip:
  - a rating shows its value with a `Change` control (`hc`, label `Change your rating: {value}`), and a weight vote
    does the same (label `Change your weight vote: {value}`, such as `Change your weight vote: 2 · Journeyman`), and
    so does an age vote (label `Change your age vote: {value}`, such as `Change your age vote: 10 and up`);
  - no rating, beside another value, shows `+ Add yours` (`hc add`, label `Add your rating`), and no weight vote does
    the same (label `Add your weight vote`), and so does no age vote (label `Add your age vote`);
  - a rating, a weight vote or an age vote that was cleared shows `Cleared` in `--muted` with no control;
  - a value whose change waits to be sent shows the `Pending` chip under the value;
  - a value whose send failed shows the `Failed` chip under the value, and a cleared one shows `Cleared` with the
    `Failed` chip.
  A value in a `Change` control starts at the top of its cell, as a plain value does.
- Cells:

| Heading | Value |
|---|---|
| `Rating` | `8.5`. A whole number or a half has one decimal. Any other rating shows as it is, such as `7.3` or `7.25`. |
| `Weight` | `{level} · {name}`, such as `2 · Journeyman` |
| `Player count` | `Best with {counts}`, such as `Best with 4`. A count shows as BGG writes it. |
| `Age` | `{age} and up`, such as `10 and up` |

- Layout: the layout of the BGG table, with the same rows of two on a phone.
- States:
  - A value I do not have is left out with its heading, and the table has fewer columns. The Rating, Weight and Age cells are the exception: they show `+ Add yours` when another value exists.
  - With none of the four values, the one line `You have not rated or voted on this game yet.` (`hz`) with the button `Add yours`
    (`pill sm`) replaces the table. The heading `Yours` stays. The button opens the table with `+ Add yours` for the rating, the weight vote and the age vote.
  - A game added by hand has no Yours section.

### 6.25 Back bar with the actions menu (`mhead`, `mact`)

- Parts: a back link `Shelf` with a back icon, in `--accent`, 44px high; a centred title cut with an
  ellipsis; and a 44px actions button.
- The actions button has `aria-label="Edit or remove"` and `aria-haspopup="dialog"`. It opens a
  bottom sheet with the game name as its title.
- Actions: `Edit details`, and `Remove from shelf` in `--fail`.
- States:
  - `Edit details` is disabled for a BGG game, and its sub line says
    `BGG games are read-only. The nightly refresh keeps their values.`;
  - `Remove from shelf` has the sub line `Its {n} expansions go too.` when the game has expansions.
- Rules: the bar is sticky. With no game, it has no title and no actions button.

### 6.26 Folded details (`mdet`)

- Parts: a `details` element with a `summary` in `--accent`, and its content.
- The summary is at least 40px high, and 34px inside a job card, with a 44px hit area (§7.2).
- States: closed by default, and open.
- Rules:
  - On a phone the snapshot table is folded under `Every snapshot · {n}`.
  - A job card folds its facts under `Details`.

### 6.27 Job card (`mjob`)

- Parts: a ring, the job name, the status word, `Last {time} · next {time}`, an optional small
  primary pill, and the folded details.
- Details: `Schedule`, `Last run`, `Next run`, `Result`, and one line on what the job does.
  - Collection sync result: `Scheduled run` or `Manual run`, then ` · {first sentence of the message}`
    when the run failed or stopped. The app holds no sync counts.
  - Game refresh result: `{n} changed, {n} not read`, with the failure in the same form.
  - The schedule reads `daily at {HH:MM} UTC`, from the next run, else `not scheduled`.
- States:

| Level | Status word | Word colour | Ring |
|---|---|---|---|
| `ok` | `Up to date` | `--ok` | `--ok` |
| `warn` | `{n} games not read` | `--stale` | `--stale` |
| `stale` | `Missed run` or `Missed runs` | `--stale` | `--stale` |
| `fail` | `Last run failed` | `--fail` | `--fail` |
| `none` | `No runs yet` | `--muted` | `--muted` outline |
| `off` | `Not scheduled` or `Not configured` | `--muted` | `--muted` outline |
| `busy` | `Running now` | `--text` | `--accent`, pulsing |

- Rules:
  - With no run, the last run reads `never`. With no schedule, the next run reads `not scheduled`.
  - The Collection sync card has `Sync now`. While it runs, the button reads `Syncing…` and is
    disabled. It is also disabled while BGG is unreachable.
  - When sync is off, a `stale` callout replaces the button: `Not scheduled: BGG_USERNAME is empty.`
    or `BGG is not configured. Set BGG_BEARER_TOKEN and BGG_USERNAME to turn on search and sync.`

### 6.28 Bottom tab bar (`mbar`, `mtab`)

- Parts: a fixed 58px `--s1` bar with a `--line` top border and four tabs. Each tab has a line icon
  and a label.
- States:
  - active tab: `--accent`, a shape mark such as a bar or a pill, and `aria-current="page"`;
  - other tabs: `--muted`, with no mark.
- Rules:
  - The active tab is never marked by colour alone. The shape mark gives at least 3:1 against
    `--s1`, and the label and icon on it keep an allowed pair of §2.
  - The bar is a `nav` with `aria-label="Main"`.
  - The Pulse badge (§6.13) sits on the Pulse icon, 18px high.

States

### 6.29 Loading (skeleton, `skel`, `mskel`)

- Parts: `--s1` blocks in the shape of the content, with a shimmer that repeats every 1.3s.
- Desktop: skeleton cards in the grid, 260px high.
- Phone: skeleton rows, with a 48px square and two lines.
- States: shows until the data arrives, then the content or another state replaces it.
- Rules: the loading list has `aria-busy="true"`.

### 6.30 Empty (`state`)

- Parts: a state box with a heading, one or two sentences, and the actions.
- Shelf: `Your shelf is empty`; `Find a game on BGG or add one by hand.`; the primary `Find a game`.
  When sync is on, add `Or import your BGG collection.` and the button `Import from BGG`.
- Charts: `No BGG games yet`; `Charts need games from BGG. Games added by hand have no history.`;
  the primary `Find a game`.
- Rules: an empty state is not an error and uses no status colour.

### 6.31 Error with Try again (`state`)

- Parts: a heading that names what did not load, the message, and the primary `Try again`.
- Headings: `The shelf did not load`, `Health unknown` (Pulse), `Not available` (Find) and
  `No charts` (Charts). `Find` and `Charts` show no button.
- States: `Try again` loads again and shows the loading state.
- Rules: the message says what failed. It shows no raw exception.

### 6.32 No match with Clear filters (`state`)

- Parts: a state box with a heading, and a button or a hint.
- States:
  - `Nothing on the shelf matches` with `Clear filters`;
  - `No expansion matches` with `Clear filters`;
  - `No expansions on your shelf` with `Add one from a base game's page, or search BGG on Find.`
    and no button.
- Rules: `Clear filters` removes the search text and every filter.

### 6.33 Stale (old values)

- Parts: the `Old values` cover flag, the dashed `--stale` border, the status dot, the status word,
  the `stale` chip, the `stale` callout and the stale banner.
- Callout texts:
  - `A refresh was missed.`
  - `Last refresh could not read it.`
- Banner text: `{job} missed run. Values may be old.` or `{job} missed runs. Values may be old.`
- States: a game has old values when the last refresh could not read it, or the refresh missed its
  last run.
- Rules:
  - The old values stay on screen. Only their marks change.
  - No old-values string shows a refresh time for the game. The app holds no such time, so the
    `Values from {time}` part of the reference design is left out.

### 6.34 Failed, pending and by hand

| State | Flag | Chip | Dot | Callout on the game page |
|---|---|---|---|---|
| Failed | `Failed` | `failed` | `--fail` | `callout fail`: `Not added on BGG. The game stays on your shelf and the sync keeps it.` with the link `Retry in the jobs dashboard` |
| Pending | `Pending` | `pending` | `--pend` | `callout pend`: `Waiting to be sent to BGG.` then `This takes a few seconds.` or `BGG is unreachable, so it waits and retries.` |
| By hand | `By hand` | `hand` | None | None |

- The failed callout shows no error text and no attempt count.
- A game added by hand has no BGG values and no history. Its freshness line is
  `Added by hand. No BGG values.`
- The freshness line of a fresh BGG game is `Read from BGG`, with no refresh time for the game. Add
  `· next refresh {time}` when the refresh is scheduled.

### 6.35 Game not found (`state`)

- Parts: `This game is gone`, `It was removed or never existed.`, and the primary
  `Back to the shelf`.
- States: shows when the address names a game that is not in the collection.
- Rules: the Shelf tab stays active.

### 6.36 BGG not configured and BGG unreachable banners

| Case | Desktop (`banner`) | Phone (`mban`) |
|---|---|---|
| Not configured | `warn`: `BGG is not configured. Add games by hand. Set BGG_BEARER_TOKEN and BGG_USERNAME to turn on search and sync.` | `warn`: `BGG is not configured. Add games by hand.` |
| Unreachable | `fail`: `BGG is unreachable. Search is off and writes wait in the queue.` with the link `See Pulse` | `fail`: `BGG is unreachable. Writes wait.` |
| Missed run | `warn`: the stale banner text of §6.33 with the link `See Pulse` | `warn`: the same text |

- A phone banner is one short line with `--r-s` corners and a warning icon. The whole banner links to
  Pulse and ends with `Pulse ›`.
- Not configured wins over unreachable, which wins over a missed run.
- The collection still loads, and stored values stay on screen.
- Controls that need BGG are off.

## 7. Wording and Accessibility

### 7.1 Wording

- Use sentence case for labels and messages. Use Title Case only for the app name.
- Use the user's words: "collection", "game", "expansion".
- A removal says `Remove`, never `Delete`. (The code uses `Delete` in names; the UI does not.)
- A progress label uses the `-ing` form and ends with `…`.
- Error messages say what failed and, where possible, what the user can do. They never show a raw
  exception or a stack trace.
- Glyphs are functional, never decoration:
  - ★ for rating;
  - the puzzle icon for expansions;
  - `›` for a link onward, and `←` for the back link of the desktop game page;
  - `→` in the first-to-last line of a chart;
  - `×` or the close icon for close and remove;
  - ⚠ for a warning. Use the text form (U+26A0 with U+FE0E), not the emoji;
  - `▲` and `▼` for rank marks;
  - `≤` for a maximum play time;
  - `·` between parts of one line, and `•` between different metrics.
- Icons are line icons in the text colour, and are `aria-hidden`.

Shelf copy rules:
- Weight shows as the level name.
- The weight figure joins the level name only while the sort is by weight, and on the game page.
- No rank on cards or in the sort menu.
- A fact with no value is left out, never shown as a dash.

Weight levels:
- A weight belongs to the first level whose upper bound is equal to or greater than the weight.
- A weight above 5.0 belongs to Grandmaster.
- A game with no weight has no level.

| Level | BGG weight |
|---|---|
| Apprentice | 1.00–1.50 |
| Journeyman | 1.51–2.40 |
| Adept | 2.41–3.40 |
| Expert | 3.41–4.20 |
| Grandmaster | 4.21–5.00 |

Number and date formats:
- Rating: one decimal.
- Weight figure outside the History section: at most two decimals. The game page and the weight
  `title` show two decimals.
- Rating count:
  - below 1,000, the full number (`842`);
  - from 1,000, one decimal and `k` (`52.9k`), and a whole value drops the decimal (`12k`);
  - from 1,000,000, the same rule with `M` (`1.2M`, `2M`);
  - with words, `{count} ratings`, and `1 rating` for one.
- Date: `2026-12-03`.
- Relative date: `today`, `yesterday`, `N days ago` (under 7 days), `N weeks ago`, `N months ago`,
  `N years ago`.
- Relative time, for a value with a time of day: `just now` (under 1 minute), `N minutes ago`,
  `N hours ago` (under 24 hours), then the relative date from `yesterday` on. One minute is
  `1 minute ago`, and one hour is `1 hour ago`.
- A time in the future uses the same units: `in N minutes`, `in N hours`.
- A clock time of a job is `HH:MM UTC`.

### 7.2 Accessibility

- Every control has a visible focus ring: 3px `--accent`, 2px offset, on `:focus-visible`. The big
  search field of Find and the phone search box mark focus with an `--accent` border.
- Every control works with the keyboard, the stacked chart included (left and right arrow keys).
- Status is never shown by colour alone. A word, a flag or a chip gives it.
- One exception: the pointer dot on the phone expansion button (§6.18) and on the cover expansion
  badge (§6.20). The family that each one opens shows the status words.
- The active tab has `aria-current="page"` on both tab bars.
- The status dot and the cover flag have a screen-reader name.
- A sheet moves focus into itself when it opens.
- A sheet keeps focus inside while it is open.
- A sheet returns focus to the control that opened it when it closes.
- On a phone every control has a hit area of at least 44 by 44px. The drawn size may be smaller;
  padding or an invisible extension makes the hit area.
- Tab pages have the visually hidden `h1`.
- Every input has a visible label. The phone and desktop search boxes use an `aria-label` and a
  placeholder.
- Icon-only buttons have an `aria-label`.

## 8. Checklist

A reviewer applies this list to one Shelf screen.

- [ ] Colours, radii and shadows come from tokens. Fixed values are used only as §2 lists them.
- [ ] Text uses only the allowed pairs of §2.
- [ ] One primary action per view or sheet. Danger only for removal.
- [ ] Async buttons show a loading state and recover on failure.
- [ ] Every input has a visible label. Icon-only buttons have an `aria-label`.
- [ ] The screen has its desktop layout and its phone layout, at the breakpoints of §4.
- [ ] Tab pages have the hidden `h1`. The active tab has `aria-current="page"`.
- [ ] Focus ring and keyboard use on every control. A sheet returns focus when it closes.
- [ ] Status is not shown by colour alone, except the pointer dot of §7.2. Dots and flags have a
  screen-reader name.
- [ ] The active tab of a bottom bar, at 860px or less, has its shape mark (§4.3, §6.28).
- [ ] Tap targets are at least 44px on a phone.
- [ ] The loading, empty, error and no-match states show where the screen loads data.
- [ ] The screen works with BGG unavailable and with BGG not configured, and shows the banner of
  §6.36.
- [ ] Wording follows §7.
- [ ] The result matches the cited mockup, or the difference was raised with the owner.
