import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { actionTestItem, holdActionTestAdd, jobTimeoutMs } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { runScheduledSyncUntilGivenUp } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { PulsePage } from '../../pages/PulsePage';

const jobSentence = 'Collection sync: last run failed';

/** A scheduled sync that failed on every attempt, with no game in the collection. */
async function seedFailedSync(page: Page, mockBgg: MockBgg, dashboard: JobsDashboardPage): Promise<CollectionPage> {
	await mockBgg.setCollectionReadError(true);
	await runScheduledSyncUntilGivenUp(dashboard);
	const collection = new CollectionPage(page);
	await collection.goto();
	return collection;
}

async function expectOneFailureBadge(pulse: PulsePage, where: string): Promise<void> {
	await expect(pulse.badge, `The badge ${where}`).toHaveText('1');
	await expect(pulse.badge).toHaveAttribute('data-tone', 'fail');
}

test.describe('Pulse — the badge and Needs attention show a failed Collection sync', { tag: ['@162IT6'] }, () => {
	test('S1 — the failed Collection sync is the one item', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedFailedSync(page, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);

		await expectOneFailureBadge(pulse, 'on the Shelf');
		await collection.openFind();
		await expectOneFailureBadge(pulse, 'on Find');

		await pulse.open();

		await expect(pulse.attentionHeading).toHaveText('Needs attention · 1');
		await expect(pulse.attentionItems).toHaveCount(1);
		await expect(pulse.attentionItems).toContainText(jobSentence);
		await expect(pulse.attentionItems).toHaveAttribute('data-kind', 'failed');
		const dashboardUrl = await pulse.dashboardUrl();
		await expect(pulse.retryLink(jobSentence)).toHaveAccessibleName('Retry in dashboard');
		await expect(pulse.retryLink(jobSentence)).toHaveAttribute('href', dashboardUrl);
		await expect(pulse.collectionSync.state).toHaveText('Last run failed');
		await expect(pulse.attention).toHaveText(/Retry or delete failed jobs in the jobs dashboard\.\s*$/);
		await expect(pulse.dashboardLink).toHaveAccessibleName('jobs dashboard');
		await expect(pulse.dashboardLink).toHaveAttribute('href', dashboardUrl);
	});

	test('S2 — a successful Sync now clears the item', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedFailedSync(page, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);
		await mockBgg.setCollectionReadError(false);

		await pulse.open();
		await pulse.syncNow.click();

		await Promise.all([expect(pulse.syncNow).toHaveText('Syncing…'), expect(pulse.syncNow).toBeDisabled()]);
		await expect(pulse.syncNow).toHaveText('Sync now', { timeout: jobTimeoutMs });
		await expect(pulse.syncNow).toBeEnabled();
		await expect(pulse.collectionSync.state).toHaveText('Up to date');
		await expect(pulse.allClear).toHaveText('All clear.');

		await collection.reload();
		await pulse.open();

		await expect(pulse.allClear).toHaveText('All clear.');
		await expect(pulse.attentionHeading).toHaveText('Needs attention · 0');
		await expect(pulse.badge).toBeHidden();
	});

	test('S3 — while a sync runs, the job is not listed as failed', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedFailedSync(page, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);
		await mockBgg.setCollectionReadError(false);
		await holdActionTestAdd(collection, mockBgg);
		// The add job looks the item up before it writes, so the collection must not list Action Test before the write.
		await mockBgg.setCollection([actionTestItem]);

		await collection.clickSyncBggAndAwaitNextStep();
		await pulse.open();

		await expect(pulse.collectionSync.state).toHaveText('Running now');
		await expect(pulse.syncNow).toHaveText('Syncing…');
		await expect(pulse.syncNow).toBeDisabled();
		await expect(pulse.attentionItems).toHaveCount(1);
		await expect(pulse.attentionItems).toContainText('Action Test is waiting to be sent to BGG');
		await expect(pulse.attentionItems).toHaveAttribute('data-kind', 'pending');
		await expect(pulse.badge).toHaveText('1');
		await expect(pulse.badge).toHaveAttribute('data-tone', 'warn');

		await mockBgg.releaseWrites();

		await expect(pulse.syncNow).toHaveText('Sync now', { timeout: jobTimeoutMs });
		await expect(pulse.syncNow).toBeEnabled();
		await expect(pulse.collectionSync.state).toHaveText('Up to date');
		await expect(pulse.allClear).toHaveText('All clear.');
		await expect(pulse.badge).toBeHidden();
	});
});
