import { expect, test } from '../../fixtures/base';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { expectTooltipNotClipped, expectTooltipShown } from '../../fixtures/geometry';
import { journeymanTooltip } from '../../fixtures/weightLevels';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Weight badge — a tooltip gives the BGG weight behind the level', { tag: ['@155IT5'] }, () => {
	test('S3 — the tooltip in the game dialog', async ({ page, request, mockBgg }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await mockBgg.setGameMetrics(catanBggId, { weight: 1.54 });
		await seedSentGame(collection, request, 'catan', 'Catan');
		await collection.reload();

		await collection.openInfo('Catan');
		const hero = collection.heroWeightBadge();
		await expect(hero.badge).toBeVisible();
		await hero.badge.hover();

		await expectTooltipShown(hero.tooltip, journeymanTooltip);
		await expectTooltipNotClipped(hero.tooltip);
	});
});
