import { expect, test } from '../../fixtures/base';
import { catanBggId, seedSentGame } from '../../fixtures/bggSeeds';
import { journeymanTooltip } from '../../fixtures/weightLevels';
import { CollectionPage } from '../../pages/CollectionPage';

test.describe('Weight — a tooltip gives the BGG weight behind the level', { tag: ['@155IT5'] }, () => {
	test('S3 — the tooltip on the game page', async ({ page, request, mockBgg }) => {
		const collection = new CollectionPage(page);
		await collection.goto();
		await mockBgg.setGameMetrics(catanBggId, { weight: 1.54 });
		await seedSentGame(collection, request, 'catan', 'Catan');
		await collection.reload();

		await collection.openInfo('Catan');

		await expect(collection.gamePage.bggCell('weight')).toHaveAttribute('title', journeymanTooltip);
	});
});
