import { esc } from './helpers.js';
import { kindWord } from './pulseModel.js';
import { bannerHtml } from './shelfPhone.js';

const SYNC_OFF = {
	noUsername: 'Not scheduled: BGG_USERNAME is empty.',
	notConfigured: 'BGG is not configured. Set BGG_BEARER_TOKEN and BGG_USERNAME to turn on search and sync.',
};

export function headHtml(ctx) {
	return `<h1 class="sr">Pulse</h1><div class="mtitle"><b>Pulse</b><span>Times in UTC</span></div>${bannerHtml(ctx.banner)}`;
}

export const skeletonHtml = () =>
	`<div data-testid="pulse-loading" aria-busy="true">${'<span class="mskel mskel-job"></span>'.repeat(2)}</div>`;

function syncButtonHtml({ sync }) {
	if (!sync.enabled) return '';
	return `<button type="button" class="pill primary sm" data-act="sync-now" data-testid="sync-now"${sync.disabled ? ' disabled' : ''}>${sync.label}</button>`;
}

function syncCalloutHtml({ sync }) {
	if (!sync.enabled) {
		const text = sync.configured ? SYNC_OFF.noUsername : SYNC_OFF.notConfigured;
		return `<p class="callout stale" data-testid="sync-off">${text}</p>`;
	}
	return sync.notice ? `<p class="callout fail" role="alert" data-testid="sync-error">${esc(sync.notice)}</p>` : '';
}

function jobHtml(job, ctx) {
	const isSync = job.id === 'sync';
	const result = job.result ? `<dt>Result</dt><dd data-testid="job-result">${esc(job.result)}</dd>` : '';
	return `<section class="mjob l-${job.level}" data-testid="job-${job.id}" data-level="${job.level}">
		<div class="mjh"><i class="ring" aria-hidden="true"></i><h2>${job.label}</h2><span class="st" data-testid="job-state">${job.state}</span></div>
		<div class="mjl"><span data-testid="job-times">${job.times}</span>${isSync ? syncButtonHtml(ctx) : ''}</div>
		${isSync ? syncCalloutHtml(ctx) : ''}
		<details class="mdet">
			<summary data-testid="job-details-${job.id}">Details</summary>
			<dl class="kv">
				<dt>Schedule</dt><dd data-testid="job-schedule">${job.schedule}</dd>
				<dt>Last run</dt><dd>${job.lastClock}</dd>
				<dt>Next run</dt><dd>${job.nextClock}</dd>
				${result}
			</dl>
			<p class="mjd">${job.does}</p>
		</details>
	</section>`;
}

export const jobsHtml = (ctx) => ctx.jobs.map((job) => jobHtml(job, ctx)).join('');

function itemHtml(item, ctx) {
	const text = `<i class="mk2 d-${item.kind}" aria-hidden="true"></i><span class="mtx"><b>${esc(item.sentence)}</b><span class="ln"><em class="t-${item.kind}" data-testid="attention-kind">${kindWord(item.kind, true)}</em> · ${esc(item.detail)}</span></span>`;
	const body = item.gameId
		? `<a href="#/game/${esc(item.gameId)}" data-testid="attention-open-${esc(item.gameId)}">${text}</a>`
		: `<span class="attention-job" data-testid="attention-job-${item.jobId}">${text}</span>`;
	const retry =
		item.kind === 'failed'
			? `<a class="mx" href="${esc(ctx.dashboardUrl)}" data-testid="attention-retry">Retry</a>`
			: '';
	return `<li class="mrow attention-row" data-testid="attention-item" data-kind="${item.kind}">${body}${retry}</li>`;
}

export function attentionHtml(ctx) {
	const { items, count } = ctx.attention;
	const list = count
		? `<ul class="mlist">${items.map((item) => itemHtml(item, ctx)).join('')}</ul>`
		: '<p class="mhint" data-testid="attention-empty">All clear.</p>';
	return `<section data-testid="attention-panel">
		<h2 class="msh2">Needs attention <span>${count}</span></h2>
		${list}
		<p class="mlink">Writes run one at a time. Retry or delete failed jobs in the <a href="${esc(ctx.dashboardUrl)}" data-testid="link-dashboard">jobs dashboard</a>.</p>
	</section>`;
}
