import type { Page } from '@playwright/test';
import { expect } from './expect';

/** The address of the page is the page of the game. */
export const expectGameAddress = (page: Page, id: string): Promise<void> =>
	expect(page).toHaveURL(new RegExp(`#/game/${id}$`));

export const expectShelfAddress = (page: Page): Promise<void> => expect(page).toHaveURL(/#\/shelf$/);
