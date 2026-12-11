import { esc } from './helpers.js';
import { bannerHtml } from './shelfPhone.js';

// The panels are the same on both layouts, and the style sheet stacks them on a phone
export { bodyHtml } from './chartsView.js';

export function headHtml(ctx) {
	return `<h1 class="sr">Charts</h1><div class="mtitle" data-testid="charts-title"><b>Charts</b><span>${esc(ctx.updated)}</span></div>${bannerHtml(ctx.banner)}`;
}

export const skeletonHtml = () =>
	`<div data-testid="charts-loading" aria-busy="true">${'<span class="mskel mskel-chart"></span>'.repeat(2)}</div>`;
