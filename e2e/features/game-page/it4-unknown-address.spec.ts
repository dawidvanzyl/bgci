import type { APIRequestContext, Page } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { expectShelfAddress } from '../../fixtures/gamePage';
import { addByHand, phoneViewport, removeByApi } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';
import { ShelfPage } from '../../pages/ShelfPage';

/** No seed returns this id. */
const unknownId = '00000000-0000-4000-8000-000000000000';

const addQuietMeadow = (request: APIRequestContext): Promise<string> => addByHand(request, { name: 'Quiet Meadow' });

async function expectGone(page: Page): Promise<void> {
	const gamePage = new GamePage(page);
	await expect(gamePage.goneState.getByRole('heading', { name: 'This game is gone' })).toBeVisible();
	await expect(gamePage.goneState).toContainText('It was removed or never existed.');
}

/** Back to the shelf opens the Shelf, which lists the game that is left. */
async function expectBackToShelf(page: Page, remainingId: string): Promise<void> {
	await new GamePage(page).backToShelfButton.click();
	await expectShelfAddress(page);
	await expect(new ShelfPage(page).card(remainingId)).toBeVisible();
}

test.describe('Game page — an unknown address says the game is gone', { tag: ['@162IT4'] }, () => {
	test('S1 — an id that never existed', async ({ page, request }) => {
		const remaining = await addQuietMeadow(request);

		await new GamePage(page).goto(unknownId);

		await expectGone(page);
		await expect(new ShelfPage(page).shelfTab).toHaveAttribute('aria-current', 'page');
		await expectBackToShelf(page, remaining);
	});

	test('S2 — the id of a removed game', async ({ page, request }) => {
		const removed = await addByHand(request, { name: 'Copper Coast' });
		await removeByApi(request, removed);
		const remaining = await addQuietMeadow(request);

		await new GamePage(page).goto(removed);

		await expectGone(page);
		await expect(new ShelfPage(page).shelfTab).toHaveAttribute('aria-current', 'page');
		await expectBackToShelf(page, remaining);
	});

	test('S3 — removing the open game returns to the Shelf, and its address is then gone', async ({ page, request }) => {
		const id = await addByHand(request, { name: 'Copper Coast' });
		const remaining = await addQuietMeadow(request);
		const gamePage = new GamePage(page);
		await gamePage.goto(id);
		await expect(gamePage.heading).toHaveText('Copper Coast');

		await gamePage.removeButton.click();

		await expect(gamePage.removeSheet).toContainText('Remove Copper Coast?');
		await expect(gamePage.removeSheet).toContainText('This cannot be undone.');

		await gamePage.confirmRemoveButton.click();

		await expectShelfAddress(page);
		await expect(new ShelfPage(page).card(remaining)).toBeVisible();

		await page.goBack();

		await expectGone(page);
	});

	test('S4 — phone: the gone state under the back bar', async ({ page, request }) => {
		await page.setViewportSize(phoneViewport);
		const remaining = await addQuietMeadow(request);
		const gamePage = new GamePage(page);

		await gamePage.goto(unknownId);

		await expectGone(page);
		await expect(gamePage.backLink).toContainText('Shelf');
		await expectBackToShelf(page, remaining);
	});
});
