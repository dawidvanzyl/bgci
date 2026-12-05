import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { runRefresh, stoppedRefreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { azulBggId, seedSentGame } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { nextRunPattern, runScheduledSyncUntilGivenUp, textThenIcon } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { SyncStatusPanel } from '../../pages/SyncStatusPanel';

const sentence = 'Sync stopped just now. BGG was unavailable.';

/** A scheduled sync against an unavailable BGG, with every attempt stopped. BGG stays unavailable. */
async function seedStoppedSync(page: Page, mockBgg: MockBgg, dashboard: JobsDashboardPage): Promise<SyncStatusPanel> {
	await mockBgg.setAvailable(false);
	await runScheduledSyncUntilGivenUp(dashboard);
	await new CollectionPage(page).goto();
	return new SyncStatusPanel(page);
}

test.describe('Sync status — a scheduled sync stops while BGG is unavailable', { tag: ['@74IT18'] }, () => {
	test('S1 — a scheduled sync against an unavailable BGG stops', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);

		const status = await seedStoppedSync(page, mockBgg, jobsDashboard);

		await expect(status.button).toHaveText(textThenIcon('Sync stopped just now'));
		await expect(status.icon).toHaveAttribute('data-tone', 'blue');
		await expect(status.button).toHaveAttribute('title', sentence);
		await expect(status.button).toHaveAccessibleName(sentence);

		await status.open();

		await expect(status.membership.result).toHaveText('Stopped');
		await expect(status.membership.runTime).toHaveText('just now');
		await expect(status.membership.message).toHaveText('BGG was unavailable.');
		await expect(status.membership.schedule).toBeVisible();
		await expect(status.membership.nextRun).toHaveText(nextRunPattern);
		const row = status.newestError();
		await expect(row.job).toHaveText('Membership sync');
		await expect(row.result).toHaveText('Stopped');
		await expect(row.message).toHaveText('BGG was unavailable.');
		await expect(status.refresh.noRun).toHaveText('No run yet');
	});

	test('S2 — the status text stays usable while BGG is down', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);
		const status = await seedStoppedSync(page, mockBgg, jobsDashboard);
		await expect(status.button).toBeEnabled();

		await status.button.click();
		await expect(status.panel).toBeVisible();
		await expect(status.membership.result).toHaveText('Stopped');

		await status.clickOutside();
		await expect(status.panel).toBeHidden();

		await status.button.click();
		await expect(status.panel).toBeVisible();
		await expect(status.membership.result).toHaveText('Stopped');
		await expect(status.button).toBeEnabled();
	});

	test('S3 — a stopped sync together with failed refresh games gives the amber icon', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);
		const collection = new CollectionPage(page);
		await collection.goto();
		await seedSentGame(collection, request, 'azul', 'Azul');
		await mockBgg.omitFromThing(azulBggId);
		await runRefresh(jobsDashboard);

		const status = await seedStoppedSync(page, mockBgg, jobsDashboard);

		await expect(status.button).toHaveText(textThenIcon('Sync stopped just now'));
		await expect(status.icon).toHaveAttribute('data-tone', 'amber');
		await expect(status.button).toHaveAttribute('title', `${sentence} The last refresh could not refresh 1 game.`);
	});
});
