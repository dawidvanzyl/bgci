import { expect, test } from '../../fixtures/base';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { expectPanelNotClipped } from '../../fixtures/geometry';
import { CollectionPage } from '../../pages/CollectionPage';
import type { WeightBadge } from '../../pages/WeightBadge';
import { WeightScale } from '../../pages/WeightScale';

const journeymanFoot = 'This game: BGG weight 1.54';

async function openScale(weight: WeightBadge, scale: WeightScale): Promise<void> {
	await expect(weight.badge).toBeVisible();
	await weight.badge.click();
	await expect(scale.panel).toBeVisible();
}

async function expectClosed(weight: WeightBadge, scale: WeightScale): Promise<void> {
	await expect(scale.all).toBeHidden();
	await expect(weight.badge).toHaveAttribute('aria-expanded', 'false');
}

test.describe('Weight scale — a click on the weight badge shows the five levels', { tag: ['@155IT6'] }, () => {
	test('S4 — the same scale in the game dialog', async ({ page, request, mockBgg }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await mockBgg.setGameMetrics(catanBggId, { weight: 1.54 });
		await seedSentGame(collection, request, 'catan', 'Catan');
		await collection.reload();
		const hero = collection.heroWeightBadge();
		const scale = new WeightScale(page);

		await collection.openInfo('Catan');
		await openScale(hero, scale);

		await scale.expectLevels('Journeyman');
		await expect(scale.foot).toHaveText(journeymanFoot);
		await expectPanelNotClipped(scale.panel);

		await page.keyboard.press('Escape');

		await expectClosed(hero, scale);
		await expect(collection.dialog).toBeVisible();

		await openScale(hero, scale);
		await collection.closeModal();
		await collection.openInfo('Catan');

		await expect(hero.badge).toBeVisible();
		await expectClosed(hero, scale);
	});
});
