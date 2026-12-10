import type { Locator } from '@playwright/test';
import { expect, test } from '../../fixtures/base';
import { handGameName, seedStatusGames } from '../../fixtures/bggSeeds';
import { CollectionPage, type ShelfView } from '../../pages/CollectionPage';

const views: { step: string; view: ShelfView; mark: (collection: CollectionPage, name: string) => Locator }[] = [
	{ step: 'Covers view', view: 'Covers', mark: (collection, name) => collection.coverFlag(name) },
	{ step: 'List view', view: 'List', mark: (collection, name) => collection.statusChip(name) },
];

const marked = [
	{ name: 'Action Test', status: 'pending', word: 'Pending' },
	{ name: 'Azul', status: 'failed', word: 'Failed' },
	{ name: handGameName, status: 'hand', word: 'By hand' },
];

test.describe('Queue BGG writes — the BGG status shows in every view mode', { tag: ['@86IT7'] }, () => {
	test('S1 to S5 — pending, failed, sent and hand-added games in each view', async ({
		page,
		request,
		mockBgg,
		jobsDashboard,
	}) => {
		test.setTimeout(120_000);
		const collection = new CollectionPage(page);
		await seedStatusGames(collection, request, mockBgg, jobsDashboard, { withHandGame: true });
		await expect(collection.cards).toHaveCount(4);

		for (const { step, view, mark } of views) {
			await test.step(step, async () => {
				await collection.setShelfView(view);
				for (const { name, status, word } of marked) {
					await expect(mark(collection, name), name).toHaveAttribute('data-status', status);
					await expect(mark(collection, name), name).toBeVisible();
					await expect(mark(collection, name), name).toHaveText(word);
				}
				await expect(collection.card('Catan')).toBeVisible();
				await expect(collection.cardLink('Catan')).toHaveAccessibleName('Catan');
				await expect(mark(collection, 'Catan')).toHaveCount(0);
			});
		}

		await mockBgg.releaseWrites();
	});

	test('S6 — the failed flag has the failed colour', async ({ page, request, mockBgg, jobsDashboard }) => {
		test.setTimeout(120_000);
		const collection = new CollectionPage(page);
		await seedStatusGames(collection, request, mockBgg, jobsDashboard, { withHandGame: true });
		await collection.setShelfView('Covers');

		const colours = await collection.coverFlag('Azul').evaluate((flag) => {
			// A probe turns the token into the same form as a computed colour.
			const probe = document.createElement('span');
			probe.style.color = 'var(--fail)';
			document.body.append(probe);
			const token = getComputedStyle(probe).color;
			probe.remove();
			return {
				ground: getComputedStyle(flag).backgroundColor,
				token,
				defined: getComputedStyle(document.documentElement).getPropertyValue('--fail').trim() !== '',
			};
		});

		expect(colours.defined, 'The --fail token is defined').toBe(true);
		expect(colours.ground).toBe(colours.token);
		await mockBgg.releaseWrites();
	});
});
