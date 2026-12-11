import { FLAG_WORDS } from './coverFlag.js';
import { esc } from './helpers.js';
import { PLAYER_CHOICES, SOURCES, TIME_CHOICES } from './shelfFilters.js';
import {
	art,
	emptyState,
	errorState,
	gameLink,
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
	factsLine,
	familyIndex,
	groupExpansions,
	plural,
	ratingLine,
	shelfCount,
	shortName,
	shortRating,
} from './shelfModel.js';
import { WEIGHT_LEVELS } from './weightLevels.js';

const SKELETON_CARDS = 8;
const ROLLUP_WORDS = { failed: 'failed', pending: 'pending', stale: 'old values' };

const BANNERS = {
	notConfigured: () =>
		'<div class="banner warn" data-testid="banner-not-configured">BGG is not configured. Add games by hand. Set BGG_BEARER_TOKEN and BGG_USERNAME to turn on search and sync.</div>',
	unreachable: () =>
		'<div class="banner fail" data-testid="banner-unreachable">BGG is unreachable. Search is off and writes wait in the queue. <a href="#/pulse" data-testid="banner-to-pulse">See Pulse</a></div>',
	stale: (banner) =>
		`<div class="banner warn" data-testid="banner-stale">${esc(banner.message)} <a href="#/pulse" data-testid="banner-to-pulse">See Pulse</a></div>`,
};

export const bannerHtml = (banner) => (banner ? BANNERS[banner.kind](banner) : '');

export function headHtml(ctx) {
	return `<p class="sub top" data-testid="shelf-freshness">${esc(ctx.freshness)}</p>${bannerHtml(ctx.banner)}`;
}

const option = (value, label, selected) =>
	`<option value="${value}"${selected ? ' selected' : ''}>${esc(label)}</option>`;

const select = (key, label, options) =>
	`<select class="pill" data-act="${key}" data-testid="shelf-${key}" aria-label="${label}">${options}</select>`;

const segment = (act, value, testId, label, pressed) =>
	`<button type="button" data-act="${act}" data-value="${value}" data-testid="${testId}" aria-pressed="${pressed}">${label}</button>`;

export function controlsHtml(ctx) {
	if (ctx.load !== 'ready' || !ctx.games.length) return '';
	const { ui } = ctx;
	const sorts = SORTS.map((sort) => option(sort.key, sort.label, ui.sort === sort.key)).join('');
	const players =
		option('', 'Any players', !ui.players) +
		PLAYER_CHOICES.map((count) => option(count, `${count} players`, ui.players === count)).join('');
	const times =
		option('', 'Any length', !ui.time) +
		TIME_CHOICES.map((time) => option(time, `≤ ${time} min`, ui.time === time)).join('');
	const sources = SOURCES.map((source) => option(source.key, source.label, ui.source === source.key)).join('');
	const levels = WEIGHT_LEVELS.map(
		({ key, label, range }) =>
			`<button type="button" class="pill sm" data-act="level" data-value="${key}" data-testid="chip-level-${key}" aria-pressed="${ui.levels.has(key)}" title="${range}">${label}</button>`
	).join('');
	const view = ui.desktopView;
	return `<div class="controls">
		<input class="search" type="search" data-act="search" data-testid="shelf-search" placeholder="Search your shelf" aria-label="Search your shelf" value="${esc(ui.q)}" autocomplete="off" />
		${select('sort', 'Sort', sorts)}${select('players', 'Players', players)}${select('time', 'Play time', times)}${select('source', 'Source', sources)}
		<span class="gap"></span>
		<div class="seg" role="group" aria-label="View">${segment('view', 'covers', 'view-grid', 'Covers', view === 'covers')}${segment('view', 'list', 'view-list', 'List', view === 'list')}</div>
	</div>
	<div class="controls">
		<div class="seg" role="group" aria-label="Show">${segment('mode', 'base', 'mode-base', 'Base games', ui.mode === 'base')}${segment('mode', 'families', 'mode-families', 'Families', ui.mode === 'families')}${segment('mode', 'expansions', 'mode-expansions', 'Expansions', ui.mode === 'expansions')}</div>
		${levels}
	</div>`;
}

function flagHtml(game, flag, ctx) {
	if (!flag || ctx.ui.desktopView !== 'covers') return '';
	return `<span class="flag ${flag}" data-testid="cover-flag-${esc(game.id)}" data-status="${flag}">${FLAG_WORDS[flag]}</span>`;
}

function chipHtml(game, flag, ctx) {
	if (!flag || ctx.ui.desktopView !== 'list') return '';
	return `<span class="chip ${flag}" data-testid="status-chip-${esc(game.id)}" data-status="${flag}">${FLAG_WORDS[flag]}</span>`;
}

// In the list the metric blocks share one line, so a separator goes between them
function metricBlocks(blocks, ctx) {
	const separator = ctx.ui.desktopView === 'list' ? '<span class="sep" aria-hidden="true">•</span>' : '';
	return blocks.filter(Boolean).join(separator);
}

function ratingBlock(game, ctx) {
	const rating = ratingLine(game, ctx.now);
	if (!rating) return '';
	const today = rating.updatedToday ? ' · <span class="today">updated today</span>' : '';
	return `<span class="meta"><span data-testid="rating-${esc(game.id)}">${rating.text}${today}</span></span>`;
}

const outline = (flag) => (flag === 'failed' ? 'fail' : flag === 'stale' ? 'stale' : '');

function stripHtml(base, kids, ctx) {
	const summary = expansionSummary(kids, ctx.flagOf);
	const minis = summary.minis
		.map(({ game, status }) => {
			const title = status ? `${game.name} · ${FLAG_WORDS[status]}` : game.name;
			const dot = status
				? `<i class="dot-${status}" data-testid="mini-dot-${esc(game.id)}" data-status="${status}"></i>`
				: '';
			return `<span class="mini" data-testid="mini-${esc(game.id)}" title="${esc(title)}">${art(game, base)}${dot}</span>`;
		})
		.join('');
	const rollup = summary.worst
		? `<small class="t-${summary.worst}" data-testid="expansion-rollup-${esc(base.id)}">${summary.rollup.map(({ status, n }) => `${n} ${ROLLUP_WORDS[status]}`).join(' · ')}</small>`
		: '';
	return `<div class="xstrip">
		<span class="minis" aria-hidden="true">${minis}</span>
		<span class="xsum"><span data-testid="expansion-count-${esc(base.id)}">${plural(summary.count, 'expansion')}</span>${rollup}</span>
		<button type="button" class="pill sm" data-act="family" data-value="${esc(base.id)}" data-testid="toggle-family-${esc(base.id)}" aria-expanded="false">Show</button>
	</div>`;
}

function baseCard(game, kids, ctx, { inFamily = false } = {}) {
	const flag = ctx.flagOf(game);
	const facts = factsLine(game)
		.map((fact) => `<span>${esc(fact)}</span>`)
		.join('');
	const blocks = [
		facts && `<span class="meta facts">${facts}</span>`,
		ratingBlock(game, ctx),
		weightHtml(game, ctx.ui.sort, 'span', 'meta wt'),
	];
	const classes = ['card base', kids.length ? 'has-exp' : '', outline(flag)].filter(Boolean).join(' ');
	return `<div class="${classes}" data-testid="game-card-${esc(game.id)}">
		${gameLink(game, flag, 'main')}
			<div class="cover" aria-hidden="true">${art(game)}${flagHtml(game, flag, ctx)}</div>
			<div class="cbody">
				<span class="ttl">${kids.length ? '<span class="basetag">Base game</span>' : ''}<b>${esc(game.name)}</b></span>
				${metricBlocks(blocks, ctx)}${chipHtml(game, flag, ctx)}
			</div>
		</a>
		${kids.length && !inFamily ? stripHtml(game, kids, ctx) : ''}
	</div>`;
}

function expansionCard(game, base, ctx, { dim = false } = {}) {
	const flag = ctx.flagOf(game);
	const rating = shortRating(game);
	const blocks = [
		`<span class="meta">${base ? `for ${esc(base.name)}` : 'Base game not on your shelf'}</span>`,
		rating && `<span class="meta"><span data-testid="rating-${esc(game.id)}">${rating}</span></span>`,
		weightHtml(game, ctx.ui.sort, 'span', 'meta wt'),
	];
	const classes = ['xcard', outline(flag), dim ? 'dim' : ''].filter(Boolean).join(' ');
	return `<div class="${classes}" data-testid="game-card-${esc(game.id)}">
		${gameLink(game, flag, 'main')}
			<div class="cover" aria-hidden="true">${art(game, base)}${flagHtml(game, flag, ctx)}</div>
			<div class="cbody">
				<span class="ttl"><span class="xtag">${puzzleIcon}Expansion</span><b>${esc(shortName(game, base))}</b></span>
				${metricBlocks(blocks, ctx)}${chipHtml(game, flag, ctx)}
			</div>
		</a>
	</div>`;
}

function familyBand({ base, kids, dimmedIds }, ctx) {
	const hide =
		ctx.ui.mode === 'families'
			? ''
			: `<button type="button" class="pill sm" data-act="family" data-value="${esc(base.id)}" data-testid="toggle-family-${esc(base.id)}" aria-expanded="true">Hide expansions</button>`;
	return `<section class="family" data-testid="family-${esc(base.id)}" aria-label="${esc(base.name)} and its expansions">
		<div class="fhead"><h2>${esc(base.name)}</h2><span class="muted">base game + ${plural(kids.length, 'expansion')}</span><span class="gap"></span>${hide}</div>
		<div class="frow">
			${baseCard(base, kids, ctx, { inFamily: true })}
			<div class="xrow">${kids.map((kid) => expansionCard(kid, base, ctx, { dim: dimmedIds.has(kid.id) })).join('')}</div>
		</div>
	</section>`;
}

const gridClass = (ctx) => (ctx.ui.desktopView === 'list' ? 'grid list' : 'grid');

const countHtml = (ctx) =>
	`<p class="sub" data-testid="shelf-count">${countLine(shelfCount(ctx.games, ctx.ui, ctx.flagOf), 'desktop')}</p>`;

function expansionsHtml(ctx) {
	const groups = groupExpansions(ctx.games, ctx.ui, ctx.flagOf);
	if (!groups.length) {
		return familyIndex(ctx.games).expansions.length ? noMatchState('No expansion matches') : noExpansionsState();
	}
	const sections = groups.map(({ base, kids, shown, total }) => {
		const heading = base
			? `<span class="xtag">${puzzleIcon}for</span><a href="#/game/${esc(base.id)}" data-testid="xgroup-base-${esc(base.id)}">${esc(base.name)}</a><span class="muted" data-testid="xgroup-count-${esc(base.id)}">${shown} of ${total}</span>`
			: 'Base game not on your shelf';
		return `<section class="xgroup" data-testid="xgroup-${base ? esc(base.id) : 'orphans'}">
			<h2>${heading}</h2>
			<div class="${gridClass(ctx)}">${kids.map((kid) => expansionCard(kid, base, ctx)).join('')}</div>
		</section>`;
	});
	return countHtml(ctx) + sections.join('');
}

function gamesHtml(ctx) {
	const rows = buildShelf(ctx.games, ctx.ui, ctx.flagOf);
	if (!rows.length) return noMatchState('Nothing on the shelf matches');
	const cards = rows.map((row) => {
		if (!row.base) return expansionCard(row.game, null, ctx);
		return row.open ? familyBand(row, ctx) : baseCard(row.base, row.kids, ctx);
	});
	return `${countHtml(ctx)}<div class="${gridClass(ctx)}">${cards.join('')}</div>`;
}

export function bodyHtml(ctx) {
	if (ctx.load === 'loading') {
		return `<div class="grid" data-testid="shelf-loading" aria-busy="true">${'<div class="skel"></div>'.repeat(SKELETON_CARDS)}</div>`;
	}
	if (ctx.load === 'error') return errorState(ctx.error);
	if (!ctx.games.length) return emptyState(ctx);
	return ctx.ui.mode === 'expansions' ? expansionsHtml(ctx) : gamesHtml(ctx);
}
