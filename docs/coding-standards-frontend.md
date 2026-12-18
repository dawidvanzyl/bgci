# Frontend Coding Standards

Conventions for the bgci frontend: vanilla JavaScript ES modules, HTML and CSS, bundled by
Vite.

> Workflow, branching, commit, PR and comment rules: `coding-standards.md`. Those rules
> outrank this document. Visual and wording rules: `design-standards.md`. Formatting is
> governed by `.editorconfig`, and by ESLint and Prettier once configured. This document
> does not repeat tool-enforced rules.

---

## 1. Project Structure

```text
frontend/
├── index.html          # Static page shell: tab bars, tab pages, game page, sheet roots
├── public/
│   ├── style.css       # All styles (design tokens as CSS variables)
│   ├── config.js       # Runtime config (untracked); config.js.example is the template
│   ├── bgg-logo.svg
│   ├── box-dragon-logo.png  # Header logo, 80px copy shown at 40px
│   ├── fonts/               # Space Grotesk woff2 files and their licence
│   ├── favicon-32.png       # Tab icon
│   └── favicon-16.png       # Tab icon
└── src/
    ├── main.js         # Entry point: DOM wiring and event binding only
    ├── state.js        # Shared mutable state and its setters
    ├── api.js          # The only module that calls fetch
    ├── shell.js        # Tab bars, tab pages and the phone breakpoint
    ├── router.js       # The tabs, and the tab and game of an address
    ├── shelfScreen.js  # Draws the Shelf and turns its events into changes
    ├── shelfView.js    # Desktop Shelf markup
    ├── shelfPhone.js   # Phone Shelf markup and sheets
    ├── shelfMarkup.js  # Markup that both Shelf layouts share
    ├── shelfModel.js   # Card values, families, groups, sort and counts
    ├── shelfFilters.js # Filter choices and matching
    ├── shelfSelections.js # The saved sort, filters, mode and views
    ├── coverFlag.js    # The one status flag of a game
    ├── freshness.js    # Old values, the freshness line and the banner
    ├── gameScreen.js   # Draws the game page and turns its events into changes
    ├── gameView.js     # Desktop game page markup
    ├── gamePhone.js    # Phone game page markup
    ├── gameMarkup.js   # Markup that both game page layouts share
    ├── gameSheets.js   # Edit, confirm and actions sheets
    ├── ratingModel.js  # The state of the rating sheet: whole number and half, the value line, and the save and clear payloads
    ├── gameModel.js    # The BGG table, the Yours table, the line under the name, callout, freshness, known expansions, payloads and error texts
    ├── writeReports.js # Keeps the failure of a write where the owner will see it
    ├── historyView.js  # The History section: metric switch, chart and snapshot table
    ├── metricHistory.js # Snapshot rows, change marks and chart points
    ├── stackedHistory.js # Rows, scales, time axis and readout of the stacked chart
    ├── stackedChartView.js # The stacked chart of All: svg, readout and selection
    ├── findScreen.js   # Draws Find and turns its events into searches and adds
    ├── findView.js     # Desktop Find markup
    ├── findPhone.js    # Phone Find markup and the Add by hand sheet
    ├── findMarkup.js   # Markup that both Find layouts share
    ├── findModel.js    # Result rows, the add-by-hand request and the Find texts
    ├── pulseScreen.js  # Draws Pulse and turns its events into a sync or a reload
    ├── pulseView.js    # Desktop Pulse markup
    ├── pulsePhone.js   # Phone Pulse markup
    ├── pulseModel.js   # Job health, needs attention, the Pulse badge and the job lines
    ├── chartsScreen.js # Draws Charts and reads the history of the latest changes
    ├── chartsView.js   # Desktop Charts markup, and the panels of both layouts
    ├── chartsPhone.js  # Phone Charts markup
    ├── chartsModel.js  # Latest changes and the weight spread
    ├── runtimeConfig.js # Values that more than one module reads from the window config
    ├── syncStatus.js   # Waits for a running sync to end
    ├── bgg.js          # BGG availability
    └── helpers.js      # Small pure utilities and button-loading helpers
```

- One responsibility per module. Add a new module before a module grows a second
  responsibility.
- Only `api.js` calls `fetch`. Every other module goes through it.
- `main.js` wires events and calls the other modules. It holds no feature logic. When the UI is
  wired it sets `data-ready="true"` on `body`, which the end-to-end tests wait for.
- State lives in `state.js`. A module changes shared state only through that module's
  exported setters.

## 2. Language and Style

- ES modules only. Use named exports. Use no globals other than the documented
  `window` config.
- Tabs for indentation, single quotes, semicolons.
- Use `const` by default. Use `let` only when the binding changes. Never use `var`.
- Look up DOM elements once at module top, as the existing modules do. Do not repeat
  `document.getElementById` inside hot paths.
- Set user-supplied text with `textContent`. When markup is built as an `innerHTML`
  template, wrap every untrusted value (game names, BGG data, URLs) in `esc()` from
  `helpers.js`.
- Handle every `fetch` failure. Show the user a message through the existing error
  helpers. Never leave a rejected promise unhandled.

## 3. Testability

New logic is split so it can be unit tested without a browser.

- Put calculations (sorting, filtering, formatting, mapping API data) in pure functions.
  They take values and return values. They do not read the DOM or `state.js` directly.
- Keep DOM code thin. It calls the pure function and applies the result.
- Unit tests use vitest, with `{issue_number}UC{n}` codes (see `coding-standards.md` §5).
  End-to-end behaviour is proven by Playwright in `e2e/`.

## 4. CSS

- Colours, radius and shadow come from the CSS variables in `:root`
  (see `design-standards.md` §2). Do not hard-code a colour that a variable covers.
- Use class selectors. Use no IDs for styling and no inline `style` attributes, except to
  toggle visibility through the `hidden` class or attribute.
- Name classes as `design-standards.md` §6 names them: a component class plus a state class, for
  example `pill primary` or `card fail`.

## 5. Configuration

- `public/config.js` is local and untracked. Every key it reads is listed in
  `config.js.example`.
- Never put secrets in the frontend.

## 6. Tooling

Run these from `frontend/`:

| Script | Purpose |
|---|---|
| `npm run lint` | ESLint (`eslint.config.js`) |
| `npm run format:check` / `npm run format` | Prettier (`.prettierrc`), JavaScript files only |
| `npm run test` | vitest, files in `tests/**/*.test.js` |
| `npm run build` | Vite production build |

Prettier covers `src/`, `tests/` and root `*.js` files. It does not format `index.html` or `style.css`.

## 7. Test Pattern

- Tests live in `frontend/tests/`, one `<module>.test.js` per module under `src/`.
- Build test data with a factory from `tests/factories/` (for example `createGame`). State only the fields that matter to the behaviour under test. Do not copy object literals between tests.
- Modules keep shared state in `state.js`. A test that changes it resets it in `beforeEach`.
- Tests run in Node. They import only modules that do not touch the DOM at load time. Keep new logic in such modules (see §3).
- Tag every UC test with its code: `it('does X', { tags: ['{issue_number}UC{n}'] }, () => …)`. The
  tag is the bare code, and the test name describes the behaviour.
- Register each new code in the `tags` array of `frontend/vitest.config.js`, with the code as the
  name and the behaviour as the description. A test that uses an unregistered tag fails the run.
  Add only the new lines to that file by hand.
- Run one code with `npx vitest run --tags-filter="{issue_number}UC{n}"`. The filter matches the
  whole tag, so `55UC1` never matches `55UC10`.
