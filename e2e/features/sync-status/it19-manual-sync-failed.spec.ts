import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { actionTestItem, holdActionTestAdd } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import {
	runScheduledSyncUntilGivenUp,
	statusWithIcon,
	textThenIcon,
	waitForSyncToGiveUp,
} from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { SyncStatusPanel } from '../../pages/SyncStatusPanel';

const sentence = 'Sync failed just now. Could not read your BGG collection.';
const shortMessage = 'Could not read your BGG collection.';
const fullMessage = 'Could not read your BGG collection. BGG sent a response the app could not read. Try again later.';
const manualJob = 'Membership sync (Sync BGG)';

/** A sync started with Sync BGG that cannot read the collection, with every attempt failed. */
async function seedFailedManualSync(
	page: Page,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<CollectionPage> {
	await mockBgg.setCollectionReadError(true);
	const collection = new CollectionPage(page);
	await collection.goto();
	await collection.clickSyncBgg();
	await waitForSyncToGiveUp(dashboard);
	await collection.expectSyncIdle();
	return collection;
}

test.describe('Sync status — a manual sync that cannot read the collection', { tag: ['@74IT19'] }, () => {
	test('S1 — a manual sync that cannot read the collection fails quietly', async ({ page, mockBgg }) => {
		await mockBgg.setCollectionReadError(true);
		const collection = new CollectionPage(page);
		const status = new SyncStatusPanel(page);
		await collection.goto();

		await collection.clickSyncBgg();
		await collection.expectSyncRunning();
		await collection.expectSyncIdle();

		// Read once, with no retry: a message that leaves after a while must not pass.
		const header = await status.headerActionsText();
		expect(header.all, 'Nothing but the three controls shows in the header actions').toBe(header.controls);
		await expect(status.button).toHaveText(textThenIcon('Sync failed just now'));
		await expect(status.icon).toHaveAttribute('data-tone', 'amber');
		await expect(status.button).toHaveAttribute('title', sentence);
		await expect(status.button).toHaveAccessibleName(sentence);

		await status.open();

		await expect(status.membership.result).toHaveText('Failed');
		await expect(status.membership.runTime).toHaveText('just now');
		await expect(status.membership.message).toHaveText(shortMessage);
		const row = status.newestError();
		await expect(row.job).toHaveText(manualJob);
		await expect(row.result).toHaveText('Failed');
		await row.showDetails.click();
		await expect(row.hideDetails).toBeVisible();
		await expect(row.message).toHaveText(fullMessage);
		await expect(status.panel).not.toContainText(/Data at the root level|Line \d+, position \d+|Exception/, {
			useInnerText: true,
		});
	});

	test('S2 — the failure survives a reload', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedFailedManualSync(page, mockBgg, jobsDashboard);
		const status = new SyncStatusPanel(page);

		await collection.reload();

		await expect(status.button).toHaveText(statusWithIcon('Sync failed'));
		await expect(status.icon).toHaveAttribute('data-tone', 'amber');
		await status.open();
		await expect(status.newestError().job).toHaveText(manualJob);
		await expect(status.newestError().result).toHaveText('Failed');
	});

	test('S3 — while the next manual sync runs, the status keeps the failed run; then it updates', async ({
		page,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedFailedManualSync(page, mockBgg, jobsDashboard);
		const status = new SyncStatusPanel(page);
		await mockBgg.setCollectionReadError(false);
		await holdActionTestAdd(collection, mockBgg);
		// The add job looks the item up before it writes, so the collection must not list Action Test before the write.
		await mockBgg.setCollection([actionTestItem]);

		await collection.clickSyncBggAndAwaitNextStep();

		await collection.expectSyncRunning();
		await expect(status.button).toHaveText(statusWithIcon('Sync failed'));
		await expect(status.icon).toHaveAttribute('data-tone', 'amber');
		await status.open();
		await expect(status.membership.result).toHaveText('Failed');

		await status.clickOutside();
		await expect(status.panel).toBeHidden();
		await mockBgg.releaseWrites();
		await collection.expectSyncIdle();

		await expect(status.button).toHaveText('Synced just now');
		await expect(status.icon).toHaveCount(0);
		await expect(status.button).not.toHaveAttribute('title');
		await status.open();
		await expect(status.membership.result).toHaveText('Succeeded');
		const row = status.newestError();
		await expect(row.job).toHaveText(manualJob);
		await expect(row.result).toHaveText('Failed');
	});

	test('S4 — a scheduled sync is labelled without (Sync BGG)', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		await mockBgg.setCollectionReadError(true);
		await runScheduledSyncUntilGivenUp(jobsDashboard);
		const status = new SyncStatusPanel(page);

		await new CollectionPage(page).goto();

		await expect(status.button).toHaveText(statusWithIcon('Sync failed'));
		await expect(status.icon).toHaveAttribute('data-tone', 'amber');
		await status.open();
		await expect(status.newestError().job).toHaveText('Membership sync');
		await expect(status.newestError().result).toHaveText('Failed');
	});
});
