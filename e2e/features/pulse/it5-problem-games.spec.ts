import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { refreshTestTimeoutMs, runRefresh } from '../../fixtures/bggRefresh';
import { gameIdOf, holdActionTestAdd, seedFailedGame, waitForBggStatus } from '../../fixtures/bggSeeds';
import type { MockBgg } from '../../fixtures/mockBgg';
import { syncJobId } from '../../fixtures/syncStatus';
import { ChartsPage } from '../../pages/ChartsPage';
import { CollectionPage } from '../../pages/CollectionPage';
import type { JobsDashboardPage } from '../../pages/JobsDashboardPage';
import { PulsePage } from '../../pages/PulsePage';

const failedSentence = 'Azul was not added on BGG';
const pendingSentence = 'Action Test is waiting to be sent to BGG';

/** One succeeded sync and one succeeded refresh of an empty collection, so both jobs are up to date. */
async function seedJobsUpToDate(dashboard: JobsDashboardPage): Promise<void> {
	await dashboard.triggerRecurringJob(syncJobId);
	await dashboard.waitUntilSucceeded('BGG sync');
	await runRefresh(dashboard);
}

/** Both jobs up to date, Azul with a failed add and Action Test with a held add. The page is reloaded at the end. */
async function seedTwoProblemGames(
	page: Page,
	request: APIRequestContext,
	mockBgg: MockBgg,
	dashboard: JobsDashboardPage
): Promise<CollectionPage> {
	await seedJobsUpToDate(dashboard);
	const collection = new CollectionPage(page);
	await collection.goto();
	await seedFailedGame(collection, request, mockBgg, dashboard, 'azul', 'Azul');
	await holdActionTestAdd(collection, mockBgg);
	await collection.reload();
	return collection;
}

async function expectTwoProblemsBadge(pulse: PulsePage, where: string): Promise<void> {
	await expect(pulse.badge, `The badge ${where}`).toHaveText('2');
	await expect(pulse.badge).toHaveAttribute('data-tone', 'fail');
	await expect(pulse.badge).toHaveAttribute('title', '2 items need attention');
	await expect(pulse.tab).toHaveAccessibleName('Pulse, 2 items need attention');
}

test.describe('Pulse — the badge and Needs attention show the games with a problem', { tag: ['@162IT5'] }, () => {
	test('S1 — the badge shows 2 on every tab', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedTwoProblemGames(page, request, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);

		await expectTwoProblemsBadge(pulse, 'on the Shelf');

		await collection.openFind();
		await expectTwoProblemsBadge(pulse, 'on Find');

		const charts = new ChartsPage(page);
		await charts.open();
		await expect(charts.heading).toBeAttached();
		await expectTwoProblemsBadge(pulse, 'on Charts');

		await collection.openShelf();
		await collection.openInfo('Azul');
		await expectTwoProblemsBadge(pulse, 'on the page of a game');

		await pulse.open();
		await expectTwoProblemsBadge(pulse, 'on Pulse');
	});

	test('S2 — Needs attention lists both games, and each opens its page', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedTwoProblemGames(page, request, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);
		const azulId = await gameIdOf(request, 'Azul');
		const actionTestId = await gameIdOf(request, 'Action Test');

		await pulse.open();

		await expect(pulse.attentionHeading).toHaveText('Needs attention · 2');
		await expect(pulse.attentionItems).toHaveCount(2);
		await expect(pulse.attentionItems.nth(0)).toContainText(failedSentence);
		await expect(pulse.attentionItems.nth(0)).toHaveAttribute('data-kind', 'failed');
		await expect(pulse.itemKind(failedSentence)).toHaveText('Failed');
		await expect(pulse.retryLink(failedSentence)).toHaveAccessibleName('Retry in dashboard');
		await expect(pulse.retryLink(failedSentence)).toHaveAttribute('href', await pulse.dashboardUrl());
		await expect(pulse.attentionItems.nth(1)).toContainText(pendingSentence);
		await expect(pulse.attentionItems.nth(1)).toHaveAttribute('data-kind', 'pending');
		await expect(pulse.itemKind(pendingSentence)).toHaveText('Pending');
		await expect(pulse.retryLink(pendingSentence)).toBeHidden();
		await expect(pulse.collectionSync.state).toHaveText('Up to date');
		await expect(pulse.gameRefresh.state).toHaveText('Up to date');

		await pulse.openGameLink(azulId).click();

		await expect(page).toHaveURL(new RegExp(`#/game/${azulId}$`));
		await expect(collection.gamePage.heading).toHaveText('Azul');

		await pulse.open();
		await pulse.openGameLink(actionTestId).click();

		await expect(page).toHaveURL(new RegExp(`#/game/${actionTestId}$`));
		await expect(collection.gamePage.heading).toHaveText('Action Test');
	});

	test('S3 — the badge follows the games', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		const collection = await seedTwoProblemGames(page, request, mockBgg, jobsDashboard);
		const pulse = new PulsePage(page);
		await mockBgg.releaseWrites();
		await waitForBggStatus(request, 'Action Test', 'sent');

		await collection.reload();

		await expect(pulse.badge).toHaveText('1');
		await expect(pulse.badge).toHaveAttribute('data-tone', 'fail');
		await expect(pulse.badge).toHaveAttribute('title', '1 item needs attention');

		await pulse.open();

		await expect(pulse.attentionHeading).toHaveText('Needs attention · 1');
		await expect(pulse.attentionItems).toHaveCount(1);
		await expect(pulse.attentionItems).toContainText(failedSentence);
	});

	test('S4 — a pending game alone gives the warning tone', async ({ page, mockBgg, jobsDashboard }) => {
		test.setTimeout(refreshTestTimeoutMs);
		await seedJobsUpToDate(jobsDashboard);
		const collection = new CollectionPage(page);
		await collection.goto();
		await holdActionTestAdd(collection, mockBgg);
		const pulse = new PulsePage(page);

		await collection.reload();

		await expect(pulse.badge).toHaveText('1');
		await expect(pulse.badge).toHaveAttribute('data-tone', 'warn');
	});
});
