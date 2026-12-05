import type { Locator, Page } from '@playwright/test';
import { expect } from './expect';

/** Presses Tab until the element has the keyboard focus, at most `limit` times. */
export async function tabUntilFocused(page: Page, target: Locator, limit = 10): Promise<void> {
	await expect(target).toBeVisible();
	for (let presses = 0; presses < limit; presses++) {
		await page.keyboard.press('Tab');
		if (await target.evaluate((element) => element === document.activeElement)) {
			return;
		}
	}
	await expect(target, `${limit} presses of Tab reach the element`).toBeFocused();
}
