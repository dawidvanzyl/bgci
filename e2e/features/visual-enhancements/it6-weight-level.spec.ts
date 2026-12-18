import { expect, test } from '../../fixtures/base';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { journeymanTooltip } from '../../fixtures/weightLevels';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Weight — the game page shows the weight with its level', { tag: ['@155IT6'] }, () => {
	test('S4 — the Weight cell shows the figure, the level and the tooltip', async ({ page, request, mockBgg }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await mockBgg.setGameMetrics(catanBggId, { weight: 1.54 });
		await seedSentGame(collection, request, 'catan', 'Catan');
		await collection.reload();

		await collection.openInfo('Catan');

		const weight = collection.gamePage.bggCell('weight');
		await expect(weight).toContainText('1.54');
		await expect(weight).toContainText('Journeyman');
		await expect(weight).toHaveAttribute('title', journeymanTooltip);
	});
});
