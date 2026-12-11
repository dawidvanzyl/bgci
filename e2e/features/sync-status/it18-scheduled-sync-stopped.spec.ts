import type { Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { runRefresh, stoppedRefreshTestTimeoutMs } from '../../fixtures/bggRefresh';
import { azulBggId, seedSentGame } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { runScheduledSyncUntilGivenUp } from '../../fixtures/syncStatus';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { PulsePage } from '../../pages/PulsePage';

const failedState = 'Last run failed';
const jobSentence = 'Collection sync: last run failed';

/** A scheduled sync against an unavailable BGG, with every attempt stopped. BGG stays unavailable. */
async function seedStoppedSync(page: Page, mockBgg: MockBgg, dashboard: JobsDashboardPage): Promise<CollectionPage> {
	await mockBgg.setAvailable(false);
	await runScheduledSyncUntilGivenUp(dashboard);
	const collection = new CollectionPage(page);
	await collection.goto();
	return collection;
}

test.describe('Sync status — a scheduled sync stops while BGG is unavailable', { tag: ['@74IT18'] }, () => {
	test('S1 — a scheduled sync against an unavailable BGG stops', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);
		await seedStoppedSync(page, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);

		await pulse.open();

		await expect(pulse.collectionSync.state).toHaveText(failedState);
		await expect(pulse.collectionSync.result).toHaveText('Scheduled run · BGG was unavailable.');
		await expect(pulse.gameRefresh.state).toHaveText('No runs yet');
	});

	test('S2 — the stopped sync stays visible while BGG is down', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(stoppedRefreshTestTimeoutMs);
		const collection = await seedStoppedSync(page, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);

		for (let reload = 1; reload <= 2; reload++) {
			await collection.reload();
			await pulse.open();

			await expect(pulse.collectionSync.state).toHaveText(failedState);
			await expect(pulse.collectionSync.result).toHaveText(/BGG was unavailable\.\s*$/);
			await expect(pulse.item(jobSentence)).toBeVisible();
		}
	});

	test('S3 — a stopped sync and a failed refresh game are both listed', async ({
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
		await seedStoppedSync(page, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);

		await expect(pulse.badge).toHaveText('2');
		await expect(pulse.badge).toHaveAttribute('data-tone', 'fail');

		await pulse.open();

		await expect(pulse.attentionItems).toHaveCount(2);
		await expect(pulse.item('Azul has old BGG values')).toHaveAttribute('data-kind', 'stale');
		await expect(pulse.item(jobSentence)).toHaveAttribute('data-kind', 'failed');
	});
});
