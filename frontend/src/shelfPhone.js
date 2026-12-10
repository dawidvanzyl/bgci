import { FLAG_WORDS, isProblem } from './coverFlag.js';
import { esc } from './helpers.js';
import { PLAYER_CHOICES, SOURCES, TIME_CHOICES, activeFilters } from './shelfFilters.js';
import {
	art,
	emptyState,
	errorState,
	gameLink,
	icon,
	noExpansionsState,
	noMatchState,
	puzzleIcon,
	weightHtml,
} from './shelfMarkup.js';
import {
	SORTS,
	buildShelf,
	countLine,
	expansionSummary,
	familyIndex,
	groupExpansions,
	plural,
	shelfCount,
	shortName,
	shortRating,
	sortGames,
	unmatchedIds,
	weightTag,
} from './shelfModel.js';
import { WEIGHT_LEVELS } from './weightLevels.js';

const SKELETON_ROWS = 9;

const BANNERS = {
	notConfigured: { tone: 'warn', testId: 'banner-not-configured', text: 'BGG is not configured. Add games by hand.' },
	unreachable: { tone: 'fail', testId: 'banner-unreachable', text: 'BGG is unreachable. Writes wait.' },
	stale: { tone: 'warn', testId: 'banner-stale' },
};

function bannerHtml(banner) {
	if (!banner) return '';
	const { tone, testId, text = banner.message } = BANNERS[banner.kind];
	return `<a class="mban ${tone}" href="#/pulse" data-testid="${testId}">${icon('warning', 16)}<span>${esc(text)}</span><b>Pulse ›</b></a>`;
}

function chipsHtml(ui) {
	const active = activeFilters(ui);
	if (!active.length) return '';
	const chips = active
		.map(
			({ key, label }) =>
				`<button type="button" class="mchip" data-act="unset" data-value="${key}" data-testid="unset-${key}" aria-label="Remove filter ${esc(label)}">${esc(label)}${icon('close', 14)}</button>`
		)
		.join('');
	return `<div class="mchips">${chips}<button type="button" class="mchip clear" data-act="clear-filters" data-testid="chips-clear">Clear all</button></div>`;
}

export function headHtml(ctx) {
	const { ui } = ctx;
	const ready = ctx.load === 'ready';
	const index = familyIndex(ctx.games);
	const on = activeFilters(ui).length;
	const scope = (mode, testId, label, count, pressed) =>
		`<button type="button" data-act="mode" data-value="${mode}" data-testid="${testId}" aria-pressed="${pressed}">${label}${ready ? `<small>${count}</small>` : ''}</button>`;
	const list = ui.phoneView === 'list';
	return `<div class="mtop">
		<div class="row">
			<label class="msearch">${icon('search', 18)}<input type="search" data-act="search" data-testid="shelf-search" placeholder="Search ${ready ? `${ctx.games.length} games` : 'your shelf'}" aria-label="Search your shelf" value="${esc(ui.q)}" autocomplete="off" /></label>
			<button type="button" class="ibtn" data-act="open-filters" data-testid="open-filters" aria-haspopup="dialog" aria-label="Sort and filter${on ? `, ${on} on` : ''}">${icon('tune')}${on ? `<span class="n">${on}</span>` : ''}</button>
		</div>
		<div class="mscope" role="group" aria-label="Show">
			${scope('base', 'mode-base', 'Games', index.bases.length + index.orphans.length, ui.mode !== 'expansions')}
			${scope('expansions', 'mode-expansions', 'Expansions', index.expansions.length, ui.mode === 'expansions')}
			<button type="button" class="ibtn flat" data-act="view-toggle" data-testid="view-toggle" aria-label="${list ? 'Show covers' : 'Show list'}">${icon(list ? 'grid' : 'rows')}</button>
		</div>
	</div>
	${chipsHtml(ui)}${bannerHtml(ctx.banner)}`;
}

function dotHtml(game, flag) {
	if (!isProblem(flag)) return '';
	return `<i class="mdot d-${flag}" role="img" aria-label="${FLAG_WORDS[flag]}" title="${FLAG_WORDS[flag]}" data-testid="status-dot-${esc(game.id)}"></i>`;
}

const statusWord = (flag) => (isProblem(flag) ? `<em class="t-${flag}">${FLAG_WORDS[flag]}</em>` : '');

function lineHtml(game, ctx, { asExpansion }) {
	const rating = shortRating(game);
	return [
		statusWord(ctx.flagOf(game)),
		asExpansion ? `<em class="xt">${puzzleIcon} Expansion</em>` : '',
		weightHtml(game, ctx.ui.sort, 'em', 'lv'),
		rating && `<span data-testid="rating-${esc(game.id)}">${rating}</span>`,
	]
		.filter(Boolean)
		.join(' · ');
}

function rowHtml(game, ctx, { base = null, name = game.name, asExpansion = false, classes = '', button = '' } = {}) {
	const flag = ctx.flagOf(game);
	const small = classes.includes('mkid') ? ' sm' : '';
	return `<li class="mrow${classes}" data-testid="game-card-${esc(game.id)}">
		${gameLink(game, flag)}
			<span class="mthw${small}"><span class="mth" aria-hidden="true">${art(game, base)}</span>${dotHtml(game, flag)}</span>
			<span class="mtx"><b>${esc(name)}</b><span class="ln">${lineHtml(game, ctx, { asExpansion })}</span></span>
		</a>${button}
	</li>`;
}

function childRows(base, kids, dimmedIds, ctx) {
	return kids
		.map((kid, position) => {
			const classes = [' mkid', position === kids.length - 1 ? ' last' : '', dimmedIds.has(kid.id) ? ' dim' : ''];
			return rowHtml(kid, ctx, { base, name: shortName(kid, base), classes: classes.join('') });
		})
		.join('');
}

function expansionButton({ base, kids, open }, ctx) {
	const { problemCount, worst } = expansionSummary(kids, ctx.flagOf);
	const problems = problemCount ? `, ${problemCount} with a problem` : '';
	const dot = worst ? `<i class="d-${worst}"></i>` : '';
	return `<button type="button" class="mx" data-act="family" data-value="${esc(base.id)}" data-testid="toggle-family-${esc(base.id)}" aria-expanded="${open}" aria-label="${plural(kids.length, 'expansion')}${problems}">${puzzleIcon}${kids.length}${dot}${icon('chevron', 14)}</button>`;
}

function listHtml(rows, ctx) {
	const items = rows.map((row) => {
		if (!row.base) return rowHtml(row.game, ctx, { asExpansion: true });
		const button = row.kids.length ? expansionButton(row, ctx) : '';
		const children = row.open ? childRows(row.base, row.kids, row.dimmedIds, ctx) : '';
		return rowHtml(row.base, ctx, { button }) + children;
	});
	return `<ul class="mlist">${items.join('')}</ul>`;
}

function badgeHtml(base, kids, ctx, openFamilyId) {
	if (!kids.length) return '';
	const { worst } = expansionSummary(kids, ctx.flagOf);
	const dot = worst ? `<i class="d-${worst}"></i>` : '';
	return `<button type="button" class="mgx" data-act="family-sheet" data-value="${esc(base.id)}" data-testid="toggle-family-${esc(base.id)}" aria-haspopup="dialog" aria-expanded="${openFamilyId === base.id}" aria-label="${plural(kids.length, 'expansion')}">${puzzleIcon}${kids.length}${dot}</button>`;
}

function coverHtml(game, ctx, { base = null, name = game.name, badge = '' } = {}) {
	const flag = ctx.flagOf(game);
	const level = weightTag(game, ctx.ui.sort);
	const under = isProblem(flag)
		? `<small class="t-${flag}">${FLAG_WORDS[flag]}</small>`
		: level
			? `<small>${weightHtml(game, ctx.ui.sort, 'span', 'lv')}</small>`
			: '';
	return `<div class="mgc${badge ? ' has-badge' : ''}" data-testid="game-card-${esc(game.id)}">
		${gameLink(game, flag)}<span class="cv" aria-hidden="true">${art(game, base)}</span><b>${esc(name)}</b>${under}</a>
		${dotHtml(game, flag)}${badge}
	</div>`;
}

const coversHtml = (cells) => `<div class="mgrid">${cells.join('')}</div>`;

function gamesHtml(ctx, openFamilyId) {
	const rows = buildShelf(ctx.games, ctx.ui, ctx.flagOf);
	if (!rows.length) return null;
	if (ctx.ui.phoneView === 'list') return listHtml(rows, ctx);
	return coversHtml(
		rows.map((row) =>
			coverHtml(row.game, ctx, { badge: row.base ? badgeHtml(row.base, row.kids, ctx, openFamilyId) : '' })
		)
	);
}

function expansionsHtml(ctx) {
	const groups = groupExpansions(ctx.games, ctx.ui, ctx.flagOf);
	if (!groups.length) return null;
	return groups
		.map(({ base, kids, shown, total }) => {
			const heading = base
				? `${puzzleIcon}<a href="#/game/${esc(base.id)}" data-testid="xgroup-base-${esc(base.id)}">${esc(base.name)}</a><span data-testid="xgroup-count-${esc(base.id)}">${shown} of ${total}</span>`
				: 'Base game not on your shelf';
			const options = (kid) => ({ base, name: shortName(kid, base) });
			const items =
				ctx.ui.phoneView === 'list'
					? `<ul class="mlist">${kids.map((kid) => rowHtml(kid, ctx, options(kid))).join('')}</ul>`
					: coversHtml(kids.map((kid) => coverHtml(kid, ctx, options(kid))));
			return `<section data-testid="xgroup-${base ? esc(base.id) : 'orphans'}"><h2 class="mgh">${heading}</h2>${items}</section>`;
		})
		.join('');
}

function skeletonHtml() {
	const row =
		'<li class="mrow"><span class="mskel mskel-cover"></span><span class="mtx"><span class="mskel mskel-title"></span><span class="mskel mskel-line"></span></span></li>';
	return `<ul class="mlist" data-testid="shelf-loading" aria-busy="true">${row.repeat(SKELETON_ROWS)}</ul>`;
}

function nothingShown(ctx) {
	if (ctx.ui.mode !== 'expansions') return noMatchState('Nothing on the shelf matches');
	return familyIndex(ctx.games).expansions.length ? noMatchState('No expansion matches') : noExpansionsState();
}

export function bodyHtml(ctx, openFamilyId) {
	if (ctx.load === 'loading') return skeletonHtml();
	if (ctx.load === 'error') return errorState(ctx.error);
	if (!ctx.games.length) return emptyState();
	const content = ctx.ui.mode === 'expansions' ? expansionsHtml(ctx) : gamesHtml(ctx, openFamilyId);
	if (content === null) return nothingShown(ctx);
	const count = countLine(shelfCount(ctx.games, ctx.ui, ctx.flagOf), 'phone');
	return `${content}<p class="mfoot" data-testid="shelf-count">${count}</p><p class="mfoot" data-testid="shelf-freshness">${esc(ctx.freshness)}</p>`;
}

function sheetHtml(testId, title, body, footer = '') {
	return `<div class="msback" data-act="close-sheet" data-testid="sheet-backdrop"></div>
		<div class="msheet" role="dialog" aria-modal="true" aria-labelledby="sheet-title" data-testid="${testId}">
			<div class="grab" aria-hidden="true"></div>
			<div class="mshh"><h2 id="sheet-title">${esc(title)}</h2><button type="button" class="ibtn flat" data-act="close-sheet" data-testid="sheet-close" aria-label="Close">${icon('close')}</button></div>
			<div class="mshb">${body}</div>
			${footer ? `<div class="mshf">${footer}</div>` : ''}
		</div>`;
}

const optionButton = (act, value, testId, label, pressed) =>
	`<button type="button" data-act="${act}" data-value="${value}" data-testid="${testId}" aria-pressed="${pressed}">${label}</button>`;

const optionGroup = (label, buttons, classes = '') =>
	`<p class="mlab">${label}</p><div class="opt${classes}" role="group" aria-label="${label}">${buttons.join('')}</div>`;

export function filterSheetHtml(ctx) {
	const { ui } = ctx;
	const choices = (act, current, values, format) => [
		optionButton(act, '', `${act}-any`, 'Any', !current),
		...values.map((value) => optionButton(act, value, `${act}-${value}`, format(value), current === value)),
	];
	const body = [
		optionGroup(
			'Sort',
			SORTS.map((sort) => optionButton('sort', sort.key, `sort-${sort.hook}`, sort.shortLabel, ui.sort === sort.key))
		),
		optionGroup('Players', choices('players', ui.players, PLAYER_CHOICES, String), ' num'),
		optionGroup(
			'Play time',
			choices('time', ui.time, TIME_CHOICES, (time) => `≤ ${time}`)
		),
		optionGroup(
			'Weight',
			WEIGHT_LEVELS.map(({ key, label }) => optionButton('level', key, `chip-level-${key}`, label, ui.levels.has(key)))
		),
		optionGroup(
			'Source',
			SOURCES.map(({ key, shortLabel }) => optionButton('source', key, `source-${key}`, shortLabel, ui.source === key))
		),
		optionGroup('View', [
			optionButton('view', 'list', 'view-list', 'List', ui.phoneView === 'list'),
			optionButton('view', 'covers', 'view-grid', 'Covers', ui.phoneView === 'covers'),
			optionButton('families-all', '', 'mode-families', 'Open every family', ui.mode === 'families'),
		]),
	].join('');
	const { shown, scope } = shelfCount(ctx.games, ui, ctx.flagOf);
	const noun = scope === 'expansions' ? 'expansion' : 'game';
	const footer = `<button type="button" class="pill" data-act="clear-filters" data-testid="filters-clear"${activeFilters(ui).length ? '' : ' disabled'}>Clear</button>
		<button type="button" class="pill primary" data-act="close-sheet" data-testid="filters-done">Show ${plural(shown, noun)}</button>`;
	return sheetHtml('filters-sheet', 'Sort and filter', body, footer);
}

/** The sheet of one family, or nothing when its base game is gone. */
export function familySheetHtml(ctx, baseId) {
	const { bases, kidsById } = familyIndex(ctx.games);
	const base = bases.find((game) => game.id === baseId);
	if (!base) return '';
	const kids = sortGames(kidsById.get(baseId), ctx.ui.sort, ctx.flagOf);
	const rows = rowHtml(base, ctx) + childRows(base, kids, unmatchedIds(kids, ctx.ui, ctx.flagOf), ctx);
	return sheetHtml('family-sheet', base.name, `<ul class="mlist">${rows}</ul>`);
}
