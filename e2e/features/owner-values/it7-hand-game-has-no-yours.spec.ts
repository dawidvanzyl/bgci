import { expect, test } from '../../fixtures/base';
import { noYoursText } from '../../fixtures/ownerValues';
import { addByHand, phoneViewport } from '../../fixtures/shelfSeeds';
import { GamePage } from '../../pages/GamePage';

test.describe('Yours — a game added by hand has no Yours section', { tag: ['@75IT7'] }, () => {
	test('S1 — desktop', async ({ page, request }) => {
		const id = await addByHand(request, { name: 'Kitchen Table Classic' });
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText('Kitchen Table Classic');
		await expect(gamePage.bggTable).toHaveCount(0);
		await expect(gamePage.yoursSection).toHaveCount(0);
		await expect(gamePage.root).not.toContainText(noYoursText);
	});

	test('S2 — phone', async ({ page, request }) => {
		const id = await addByHand(request, { name: 'Kitchen Table Classic' });
		await page.setViewportSize(phoneViewport);
		const gamePage = new GamePage(page);

		await gamePage.goto(id);

		await expect(gamePage.heading).toHaveText('Kitchen Table Classic');
		await expect(gamePage.bggTable).toHaveCount(0);
		await expect(gamePage.yoursSection).toHaveCount(0);
		await expect(gamePage.root).not.toContainText(noYoursText);
	});
});
