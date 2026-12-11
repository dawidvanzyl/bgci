import { esc } from './helpers.js';
import { kindWord } from './pulseModel.js';
import { bannerHtml } from './shelfView.js';

const SYNC_OFF = {
	noUsername: 'Not scheduled: BGG_USERNAME is empty.',
	notConfigured: 'BGG is not configured.',
};

export function headHtml(ctx) {
	return `<h1 class="sr">Pulse</h1><p class="sub top pulse-intro">Is Box Dragon in step with BGG? Times in UTC.</p>${bannerHtml(ctx.banner)}`;
}

export const skeletonHtml = () =>
	'<div class="cols pulse-cols" data-testid="pulse-loading" aria-busy="true"><div class="skel"></div><div class="skel"></div></div>';

function syncControlHtml({ sync }) {
	if (!sync.enabled) {
		const text = sync.configured ? SYNC_OFF.noUsername : SYNC_OFF.notConfigured;
		return `<p class="callout stale" data-testid="sync-off">${text}</p>`;
	}
	const notice = sync.notice
		? `<p class="callout fail" role="alert" data-testid="sync-error">${esc(sync.notice)}</p>`
		: '';
	return `<div><button type="button" class="pill primary" data-act="sync-now" data-testid="sync-now"${sync.disabled ? ' disabled' : ''}>${sync.label}</button></div>${notice}`;
}

function jobHtml(job, ctx) {
	const result = job.result ? `<dt>Result</dt><dd data-testid="job-result">${esc(job.result)}</dd>` : '';
	return `<section class="panel job l-${job.level}" data-testid="job-${job.id}" data-level="${job.level}">
		<h2 class="job-name">${job.label} · <span data-testid="job-schedule">${job.schedule}</span></h2>
		<p class="big"><i class="ring" aria-hidden="true"></i><span data-testid="job-state">${job.state}</span></p>
		<dl class="kv">
			<dt>Last run</dt><dd data-testid="job-last-run">${job.lastRun}</dd>
			<dt>Next run</dt><dd data-testid="job-next-run">${job.nextRun}</dd>
			${result}
		</dl>
		<p class="job-does">${job.does}</p>
		${job.id === 'sync' ? syncControlHtml(ctx) : ''}
	</section>`;
}

export const jobsHtml = (ctx) =>
	`<div class="cols pulse-cols">${ctx.jobs.map((job) => jobHtml(job, ctx)).join('')}</div>`;

function itemHtml(item, ctx) {
	const text = `<b>${esc(item.sentence)}</b><span>${esc(item.detail)}</span>`;
	const body = item.gameId
		? `<a class="grow attention-text" href="#/game/${esc(item.gameId)}" data-testid="attention-open-${esc(item.gameId)}">${text}</a>`
		: `<span class="grow attention-text" data-testid="attention-job-${item.jobId}">${text}</span>`;
	const retry =
		item.kind === 'failed'
			? `<a class="pill sm" href="${esc(ctx.dashboardUrl)}" data-testid="attention-retry">Retry in dashboard</a>`
			: '';
	return `<li data-testid="attention-item" data-kind="${item.kind}">
		<span class="chip ${item.kind}" data-testid="attention-kind">${kindWord(item.kind, false)}</span>
		${body}${retry}
	</li>`;
}

export function attentionHtml(ctx) {
	const { items, count } = ctx.attention;
	const list = count
		? `<ul class="rows">${items.map((item) => itemHtml(item, ctx)).join('')}</ul>`
		: '<p class="muted" data-testid="attention-empty">All clear.</p>';
	return `<section class="panel attention" data-testid="attention-panel">
		<h2>Needs attention · ${count}</h2>
		${list}
		<p class="dashboard-note">Writes run one at a time. Retry or delete failed jobs in the <a href="${esc(ctx.dashboardUrl)}" data-testid="link-dashboard">jobs dashboard</a>.</p>
	</section>`;
}
