import type { Locator } from '@playwright/test';

/**
 * Waits until the fonts are loaded and the transitions of the element and of its ancestors have ended. A delayed
 * transition counts, so a late change is not missed.
 */
export async function waitForTransitions(locator: Locator): Promise<void> {
	await locator.evaluate(async (element) => {
		await document.fonts.ready;
		await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));
		const animations: Animation[] = [];
		for (let node: Element | null = element; node; node = node.parentElement) {
			animations.push(...node.getAnimations());
		}
		await Promise.all(animations.map((animation) => animation.finished.catch(() => undefined)));
	});
}
