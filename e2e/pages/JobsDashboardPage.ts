import { type Locator, type Page } from '@playwright/test';
import { expect } from '../fixtures/expect';
import { jobsUrl } from '../fixtures/urls';

export type JobName =
	| 'BGG add'
	| 'BGG remove'
	| 'BGG refresh'
	| 'BGG sync'
	| 'BGG owner import'
	| 'BGG rating'
	| 'BGG weight vote'
	| 'BGG age vote';

export interface WaitOptions {
	/** The longest wait in milliseconds. */
	timeout?: number;
}

/** The result of a BGG add or remove job, as the Succeeded card shows it. A property the job left out is undefined. */
export interface BggJobResult {
	/** The whole text of the Result block. */
	text: string;
	requestId?: string;
	gameId?: string;
	bggId?: number;
	name?: string;
	collectionItemId?: number;
	account?: string;
	outcome?: string;
}

const listTimeoutMs = 30_000;

/** The Hangfire dashboard of the jobs service. Every Hangfire selector of the suite is here. */
export class JobsDashboardPage {
	/** The newest job id on the Succeeded list when the test started. Hangfire keeps the Succeeded rows of earlier tests. */
	private succeededBaseline = 0;

	constructor(readonly page: Page) {}

	/** Remembers the newest Succeeded job, so `waitUntilSucceeded` counts only the jobs of this test. */
	async markSucceededBaseline(): Promise<void> {
		await this.openSucceeded();
		this.succeededBaseline = Math.max(0, ...(await this.listedJobIds()));
	}

	/** The ids of the jobs in the list that is open. */
	private async listedJobIds(name?: JobName): Promise<number[]> {
		const rows = name ? this.jobRows(name) : this.page.locator('tr.js-jobs-list-row');
		const links = await rows.getByRole('link', { name: /^#?\d+$/ }).allTextContents();
		return links.map((text) => Number(text.replace('#', '')));
	}

	async openProcessing(): Promise<void> {
		await this.page.goto(`${jobsUrl}/jobs/processing`);
	}

	async openSucceeded(): Promise<void> {
		await this.page.goto(`${jobsUrl}/jobs/succeeded`);
	}

	async openFailed(): Promise<void> {
		await this.page.goto(`${jobsUrl}/jobs/failed`);
	}

	async openRecurring(): Promise<void> {
		await this.page.goto(`${jobsUrl}/recurring`);
	}

	/** Runs the recurring job with the id at once, as the owner does with Trigger now on the Recurring Jobs page. */
	async triggerRecurringJob(id: string): Promise<void> {
		await this.openRecurring();
		const checkbox = this.page.locator(`input[name="jobs[]"][value="${id}"]`);
		await expect(checkbox, `The Recurring Jobs page lists the job "${id}"`).toBeVisible();
		await checkbox.check();
		const triggered = this.page.waitForResponse((response) => response.url().includes('/recurring/trigger'));
		const reloaded = this.page.waitForEvent('load');
		// The name of the button also holds the character of its icon, so the match is not anchored.
		await this.page.getByRole('button', { name: /Trigger now/ }).click();
		await triggered;
		// Hangfire reloads the page after the trigger. The wait stops that reload from cutting off the next step.
		await reloaded;
	}

	/** Opens the Enqueued page and follows the link of the queue to its job list. */
	async openEnqueuedQueue(queue: string): Promise<void> {
		await this.page.goto(`${jobsUrl}/jobs/enqueued`);
		await this.followQueueLink(queue);
	}

	/** Follows the link of the queue on the Enqueued page that is open. */
	private async followQueueLink(queue: string): Promise<void> {
		await this.page.getByRole('link', { name: queue, exact: true }).click();
		await this.page.waitForURL(new RegExp(`/jobs/enqueued/${queue}$`));
	}

	/**
	 * The number of jobs with the display name that are Enqueued in the queue or Processing now.
	 * Hangfire lists a queue on the Enqueued page only while it holds a job, so a missing link counts as no job.
	 * The link is followed on the same page load that counted it. A second load can come after the last job has left
	 * the queue, and then it has no link to click.
	 */
	async activeJobCount(queue: string, name: JobName): Promise<number> {
		await this.page.goto(`${jobsUrl}/jobs/enqueued`);
		let enqueued = 0;
		if ((await this.page.getByRole('link', { name: queue, exact: true }).count()) > 0) {
			await this.followQueueLink(queue);
			enqueued = await this.jobRows(name).count();
		}
		await this.openProcessing();
		return enqueued + (await this.jobRows(name).count());
	}

	/** The rows of the job list that is open, for the jobs with the display name. */
	jobRows(name: JobName): Locator {
		return this.page.locator('tr.js-jobs-list-row', { hasText: name });
	}

	/** Reloads the Failed list until it holds a job with the display name. */
	async waitUntilFailed(name: JobName, { timeout = listTimeoutMs }: WaitOptions = {}): Promise<void> {
		await expect
			.poll(
				async () => {
					await this.openFailed();
					return this.jobRows(name).count();
				},
				{ message: `A "${name}" job reaches the Failed list`, timeout }
			)
			.toBeGreaterThan(0);
	}

	/** Reloads the Succeeded list until it holds at least `count` jobs with the display name that are newer than the baseline. */
	async waitUntilSucceeded(name: JobName, count = 1, { timeout = listTimeoutMs }: WaitOptions = {}): Promise<void> {
		await expect
			.poll(() => this.succeededCount(name), {
				message: `At least ${count} "${name}" job reaches the Succeeded list`,
				timeout,
			})
			.toBeGreaterThanOrEqual(count);
	}

	/**
	 * On the details page of the job that is open, reloads the page until the state history holds `count` Succeeded
	 * cards and the newest state is Succeeded. A requeue runs the same job id again, so `waitUntilSucceeded`, which
	 * counts job ids newer than the baseline, cannot see the second run.
	 */
	async waitUntilJobSucceededTimes(count: number, { timeout = listTimeoutMs }: WaitOptions = {}): Promise<void> {
		await expect
			.poll(
				async () => {
					await this.page.reload();
					const succeeded = await this.stateCard('Succeeded').count();
					const newest = (await this.stateTitles())[0];
					return succeeded >= count && newest === 'Succeeded';
				},
				{ message: `The job has ${count} Succeeded cards and its newest state is Succeeded`, timeout }
			)
			.toBe(true);
	}

	/** Opens the Succeeded list and counts the jobs with the display name that are newer than the baseline. */
	async succeededCount(name: JobName): Promise<number> {
		await this.openSucceeded();
		return (await this.listedJobIds(name)).filter((id) => id > this.succeededBaseline).length;
	}

	/** The jobs with the display name in every state: Enqueued, Processing, Succeeded (since the baseline) and Failed. */
	async jobCountInAnyState(name: JobName, queue = 'bgg'): Promise<number> {
		const active = await this.activeJobCount(queue, name);
		const succeeded = await this.succeededCount(name);
		await this.openFailed();
		return active + succeeded + (await this.jobRows(name).count());
	}

	/** Opens the first Failed job with the display name and requeues it, as the owner does. */
	async retryFailed(name: JobName): Promise<void> {
		await this.openFailed();
		await this.openJob(name);
		await this.requeue();
	}

	/** Reloads the Failed list until it holds no job with the display name. */
	async waitUntilNotFailed(name: JobName): Promise<void> {
		await expect
			.poll(
				async () => {
					await this.openFailed();
					return this.jobRows(name).count();
				},
				{ message: `No "${name}" job is in the Failed list`, timeout: listTimeoutMs }
			)
			.toBe(0);
	}

	/** Opens the details of the first job with the display name in the list that is open. */
	async openJob(name: JobName): Promise<void> {
		await this.jobRows(name)
			.first()
			.getByRole('link', { name: /^#?\d+$/ })
			.click();
		await this.page.waitForURL(/\/jobs\/details\/\d+/);
	}

	/** The state history of the job whose details are open: one card per state it went through. */
	get stateHistory(): Locator {
		return this.page.locator('.state-card');
	}

	/** The titles of the state cards of the job whose details are open, in the order the page shows them. */
	async stateTitles(): Promise<string[]> {
		const titles = await this.stateHistory.locator('.state-card-title').allTextContents();
		return titles.map((title) => title.replace(/^[\s\S]*\s(\w+)\s*$/, '$1'));
	}

	/** The state card of the job whose details are open, for one state such as `Enqueued`. */
	stateCard(state: string): Locator {
		return this.stateHistory.filter({ has: this.page.locator('.state-card-title', { hasText: state }) });
	}

	/** The write request id of the job whose details are open: the first argument of `RunAsync` in the job's call. */
	async jobRequestId(): Promise<string> {
		const call = (await this.page.locator('.job-snippet-code').textContent()) ?? '';
		const match = /RunAsync\([^,]*?([0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})/i.exec(call);
		if (!match) {
			throw new Error(`The job call shows no request id: ${call}`);
		}
		return match[1];
	}

	/** The Result block of the Succeeded card of the job whose details are open. */
	get resultBlock(): Locator {
		return this.stateCard('Succeeded').locator('dt:text-is("Result:") + dd');
	}

	/** Waits for the Result block and reads its JSON. The property names are matched without regard to case. */
	async jobResult(): Promise<BggJobResult> {
		await expect(this.resultBlock, 'The Succeeded card shows a Result block').toBeVisible();
		const text = ((await this.resultBlock.textContent()) ?? '').trim();
		const properties = new Map(
			Object.entries(JSON.parse(text) as Record<string, unknown>).map(([key, value]) => [key.toLowerCase(), value])
		);
		const read = <T>(name: string): T | undefined => properties.get(name.toLowerCase()) as T | undefined;
		return {
			text,
			requestId: read<string>('RequestId'),
			gameId: read<string>('GameId'),
			bggId: read<number>('BggId'),
			name: read<string>('Name'),
			collectionItemId: read<number>('CollectionItemId'),
			account: read<string>('Account'),
			outcome: read<string>('Outcome'),
		};
	}

	/** The exception message of each Failed card of the job whose details are open, in the order the page shows them. */
	get failureMessages(): Locator {
		return this.stateCard('Failed').locator('.state-card-body > p.text-muted');
	}

	/** The state cards whose reason is a retry of Hangfire. Hangfire cuts the error text in that reason. */
	get retryCards(): Locator {
		return this.stateHistory.filter({ has: this.page.locator('.state-card-text', { hasText: /^\s*Retry attempt/ }) });
	}

	async requeue(): Promise<void> {
		const requeued = this.page.waitForResponse((response) => response.url().includes('/jobs/actions/requeue/'));
		const reloaded = this.page.waitForEvent('load');
		await this.page.getByRole('button', { name: /^\s*Requeue/ }).click();
		await requeued;
		// Hangfire reloads the details page after the requeue. The wait stops that reload from cutting off the next step.
		await reloaded;
	}

	/** Deletes the job whose details are open and accepts the confirmation. */
	async deleteJob(): Promise<void> {
		this.page.once('dialog', (dialog) => dialog.accept());
		const deleted = this.page.waitForResponse((response) => response.url().includes('/jobs/actions/delete/'));
		await this.page.getByRole('button', { name: /^\s*Delete/ }).click();
		await deleted;
		// Hangfire reloads the details page after the delete, and the reloaded history ends in Deleted.
		await expect(this.stateCard('Deleted')).toBeVisible();
	}
}
