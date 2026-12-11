import { esc } from './helpers.js';
import { bannerHtml } from './shelfView.js';

const CHANGES_FAILED = 'Latest changes did not load. Open Charts again to retry.';

export function headHtml(ctx) {
	const freshness = ctx.freshness ? ` ${esc(ctx.freshness)}` : '';
	return `<h1 class="sr">Charts</h1><p class="sub top" data-testid="charts-intro">How BGG sees your collection, from the nightly refresh.${freshness}</p>${bannerHtml(ctx.banner)}`;
}

export const skeletonHtml = () =>
	`<div class="cols charts-cols" data-testid="charts-loading" aria-busy="true">${'<div class="skel"></div>'.repeat(2)}</div>`;

const markHtml = (mark, testId) =>
	mark ? `<span class="mk" data-testid="${testId}" data-tone="${mark.tone}">${mark.text}</span>` : '';

function changeHtml(row) {
	const marks = [markHtml(row.ratingMark, 'charts-rating-mark'), markHtml(row.rankMark, 'charts-rank-mark')]
		.filter(Boolean)
		.join(' • ');
	return `<li data-testid="charts-change">
		<a class="grow" href="#/game/${esc(row.gameId)}" data-testid="charts-change-open-${esc(row.gameId)}"><b>${esc(row.name)}</b><span class="sub" data-testid="charts-change-date">${row.date}</span></a>
		<span class="marks">${marks}</span>
	</li>`;
}

function changesHtml({ status, rows }) {
	if (status === 'loading') {
		return '<div class="skel" data-testid="charts-changes-loading" aria-busy="true"></div>';
	}
	if (status === 'error') return `<p class="sub" data-testid="charts-changes-error">${CHANGES_FAILED}</p>`;
	if (!rows.length) return '<p class="sub" data-testid="charts-changes-none">No changes since games were added.</p>';
	return `<ul class="rows">${rows.map(changeHtml).join('')}</ul>`;
}

// The bar is drawn in SVG, so its length needs no inline style
function levelHtml({ key, label, range, count, share }) {
	const bar = count ? `width="${share}%" rx="7"` : 'class="stub" width="4" rx="2"';
	return `<div class="bar" title="${range}" data-testid="charts-level-${key}">
		<span>${label}</span>
		<svg aria-hidden="true"><rect ${bar} height="100%" /></svg>
		<b data-testid="charts-level-count">${count}</b>
	</div>`;
}

export function bodyHtml(ctx) {
	return `<div class="cols charts-cols">
		<section class="panel" data-testid="charts-changes"><h2>Latest changes</h2>${changesHtml(ctx.changes)}</section>
		<section class="panel" data-testid="charts-spread"><h2>Weight spread</h2><div class="bars">${ctx.spread.map(levelHtml).join('')}</div></section>
	</div>`;
}
