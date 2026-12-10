import { type Locator, type Page } from '@playwright/test';
import { expect } from '../fixtures/expect';
import { GamePage } from './GamePage';

export interface GameDetails {
	name: string;
	year?: string;
	rating?: string;
	minPlayers?: string;
	maxPlayers?: string;
	bestPlayersMin?: string;
	bestPlayersMax?: string;
	playTime?: string;
	minPlayTime?: string;
	maxPlayTime?: string;
	weight?: string;
	minAge?: string;
	cover?: string;
	description?: string;
	categories?: string;
	mechanics?: string;
	designers?: string;
	artists?: string;
	publishers?: string;
	subdomains?: string;
}

export type FormField = keyof GameDetails;

const fieldIds: Record<FormField, string> = {
	name: '#form-name',
	year: '#form-year',
	rating: '#form-bgg-rating',
	minPlayers: '#form-min-players',
	maxPlayers: '#form-max-players',
	bestPlayersMin: '#form-best-player-count-min',
	bestPlayersMax: '#form-best-player-count-max',
	playTime: '#form-play-time',
	minPlayTime: '#form-min-play-time',
	maxPlayTime: '#form-max-play-time',
	weight: '#form-bgg-weight',
	minAge: '#form-min-age',
	cover: '#form-cover',
	description: '#form-description',
	categories: '#form-categories',
	mechanics: '#form-mechanics',
	designers: '#form-designers',
	artists: '#form-artists',
	publishers: '#form-publishers',
	subdomains: '#form-subdomains',
};

export const listFields = ['categories', 'mechanics', 'designers', 'artists', 'publishers', 'subdomains'] as const;

const escapeRegExp = (text: string): string => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

export interface Box {
	top: number;
	bottom: number;
	left: number;
	right: number;
	width: number;
}

export type ShelfView = 'Covers' | 'List';

export class CollectionPage {
	readonly emptyState: Locator;
	readonly syncButton: Locator;
	/** Every card of the Shelf. */
	readonly cards: Locator;
	readonly noMatchState: Locator;
	/** The page of the open game. */
	readonly gamePage: GamePage;
	readonly bggResults: Locator;
	readonly statusBanner: Locator;
	private readonly bggSearchInput: Locator;
	readonly saveButton: Locator;
	readonly modalTitle: Locator;
	readonly cancelButton: Locator;
	/** The inline warning of the Add from BGG form. */
	readonly modalWarning: Locator;
	private readonly shelfSearch: Locator;

	constructor(private readonly page: Page) {
		this.emptyState = page.getByTestId('state-empty');
		this.syncButton = page.locator('#btn-sync-bgg');
		this.cards = page.getByTestId(/^game-card-/);
		this.noMatchState = page.getByTestId('state-no-match');
		this.gamePage = new GamePage(page);
		this.bggResults = page.locator('#bgg-search-results');
		this.statusBanner = page.getByTestId('banner-unreachable');
		this.bggSearchInput = page.locator('#bgg-search-input');
		this.saveButton = page.locator('#btn-save');
		this.modalTitle = page.locator('#modal-title');
		this.cancelButton = page.locator('#btn-cancel');
		this.modalWarning = page.locator('#game-form').getByTestId('inline-warning');
		this.shelfSearch = page.getByTestId('shelf-search');
	}

	async goto(): Promise<void> {
		await this.page.goto('/');
		await this.page.locator('body[data-ready="true"]').waitFor();
	}

	/** The BGG write warning and every alert are absent from the page. The warning no longer exists. */
	async expectNoWriteWarning(): Promise<void> {
		await expect(this.page.locator('#bgg-write-warning, #expansion-bgg-write-warning, .bgg-write-warning')).toHaveCount(
			0
		);
		await expect(this.page.getByRole('alert')).toHaveCount(0);
	}

	async reload(): Promise<void> {
		await this.page.reload();
		await this.page.locator('body[data-ready="true"]').waitFor();
	}

	/** The card whose link is named by the game, alone or followed by the word of its cover flag. */
	card(name: string): Locator {
		const linkName = new RegExp(`^${escapeRegExp(name)}(?:, (?:Failed|Pending|Old values|By hand))?$`);
		return this.cards.filter({ has: this.page.getByRole('link', { name: linkName }) });
	}

	/** The link of the card. It opens the game. */
	cardLink(name: string): Locator {
		return this.card(name).getByTestId(/^open-game-/);
	}

	/** The rating line of the card. */
	ratingBadge(name: string): Locator {
		return this.card(name).getByTestId(/^rating-/);
	}

	/** The flag on the cover of the card. A sent game with fresh values has none. */
	coverFlag(name: string): Locator {
		return this.card(name).getByTestId(/^cover-flag-/);
	}

	/** The status chip of the card in the List view. */
	statusChip(name: string): Locator {
		return this.card(name).getByTestId(/^status-chip-/);
	}

	/** The weight level of the card. */
	weightLevel(name: string): Locator {
		return this.card(name).getByTestId(/^weight-/);
	}

	async setShelfView(view: ShelfView): Promise<void> {
		await this.page.getByTestId(view === 'Covers' ? 'view-grid' : 'view-list').click();
	}

	/** Reloads the page until the condition holds. */
	async reloadUntil(condition: () => Promise<boolean>, message: string): Promise<void> {
		await expect
			.poll(
				async () => {
					await this.reload();
					return condition();
				},
				{ message, timeout: 30_000 }
			)
			.toBe(true);
	}

	/** The expansion count on the strip of the base game card. */
	expansionBadge(name: string): Locator {
		return this.card(name).getByTestId(/^expansion-count-/);
	}

	async addManually(name: string): Promise<void> {
		await this.page.locator('#btn-add-manual').click();
		await this.page.locator('#form-name').fill(name);
		await this.saveButton.click();
	}

	/** Adds a game through the manual form, with every detail given, and waits until it is listed. */
	async addGame(details: GameDetails): Promise<void> {
		await this.page.locator('#btn-add-manual').click();
		await this.fillForm(details);
		await this.saveButton.click();
		await this.page.locator('#modal-overlay.hidden').waitFor({ state: 'attached' });
		await this.card(details.name).waitFor();
	}

	async fillForm(details: Partial<GameDetails>): Promise<void> {
		for (const [field, value] of Object.entries(details) as [FormField, string][]) {
			await this.page.locator(fieldIds[field]).fill(value);
		}
	}

	formField(field: FormField): Locator {
		return this.page.locator(fieldIds[field]);
	}

	/** Opens the edit sheet of a game added by hand, from its card on the Shelf. */
	async openEdit(name: string): Promise<void> {
		await this.openInfo(name);
		await this.gamePage.openEdit();
	}

	/** Opens the page of the game from its card on the Shelf. */
	async openInfo(name: string): Promise<void> {
		await this.cardLink(name).click();
		await this.gamePage.heading.filter({ hasText: name }).waitFor();
	}

	/** Leaves the open game page through its back link and waits until the page is gone. */
	async backToShelf(): Promise<void> {
		await this.gamePage.backLink.click();
		await this.gamePage.root.waitFor({ state: 'hidden' });
	}

	/** Saves the Add dialog and waits until it is closed. */
	async saveForm(): Promise<void> {
		await this.saveButton.click();
		await this.page.locator('#modal-overlay.hidden').waitFor({ state: 'attached' });
	}

	async closeModal(): Promise<void> {
		await this.page.locator('#modal-close').click();
		await this.page.locator('#modal-overlay.hidden').waitFor({ state: 'attached' });
	}

	/** Adds a known expansion on the open base game page and waits until its row shows that it is owned. */
	async addKnownBggExpansion(name: string): Promise<void> {
		await this.tryAddKnownBggExpansion(name);
		await this.gamePage.expansionStatus(name).waitFor();
	}

	/** As `addKnownBggExpansion`, but it does not wait for the owned row, because the add may be refused. */
	async tryAddKnownBggExpansion(name: string): Promise<void> {
		await this.gamePage.addExpansionButton(name).click();
	}

	/** The row of the owned known expansion on the open base game page. */
	ownedExpansion(name: string): Locator {
		return this.gamePage.ownedKnownRow(name);
	}

	/** The status chip of the owned known expansion on the open base game page. */
	ownedExpansionStatus(name: string): Locator {
		return this.gamePage.expansionStatus(name);
	}

	/**
	 * Types the query and waits for the answer of the BGG search that it starts. The page searches 400 ms after the last
	 * key. Without this wait, the next step finds the result rows only on a later retry, up to half a second after they show.
	 */
	private async fillAndAwaitSearch(input: Locator, query: string): Promise<void> {
		const answered = this.page.waitForResponse((response) => response.url().includes('/api/bgg/search?'));
		await input.fill(query);
		await answered;
	}

	async searchBgg(query: string): Promise<void> {
		await this.fillAndAwaitSearch(this.bggSearchInput, query);
	}

	/** Picks a search result and waits until the pre-filled form is open. */
	async selectBggResult(name: string): Promise<void> {
		await this.bggResults.locator('li', { hasText: name }).click();
		await this.page.locator('#game-form').waitFor();
	}

	/** Searches BGG, picks the result, and saves the pre-filled form. */
	async importFromBgg(query: string, resultName: string): Promise<void> {
		await this.fillAndAwaitSearch(this.bggSearchInput, query);
		await this.page.locator('#bgg-search-results li', { hasText: resultName }).click();
		await this.saveButton.click();
	}

	async clickSyncBgg(): Promise<void> {
		await this.syncButton.click();
	}

	/**
	 * Clicks Sync BGG, waits until the sync request has answered, and then until the page takes its next step: a second
	 * status check, or a reload of the games. So a check that follows sees what the page does after the answer.
	 */
	async clickSyncBggAndAwaitNextStep(): Promise<void> {
		let answered = false;
		let statusChecks = 0;
		const nextStep = this.page.waitForResponse((response) => {
			const { pathname } = new URL(response.url());
			if (pathname === '/api/sync/bgg') {
				answered = true;
				return false;
			}
			if (!answered) {
				return false;
			}
			if (pathname === '/api/sync/bgg/status') {
				statusChecks++;
				return statusChecks === 2;
			}
			return pathname === '/api/games';
		});
		await this.syncButton.click();
		await (await nextStep).finished();
		// Two frames let the page handle the answer and draw the result.
		await this.page.evaluate(
			() => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)))
		);
	}

	/** The sync button shows its progress label and takes no click. */
	async expectSyncRunning(): Promise<void> {
		await Promise.all([expect(this.syncButton).toHaveText('Syncing…'), expect(this.syncButton).toBeDisabled()]);
	}

	/** The sync button is back to its idle label and takes a click again. */
	async expectSyncIdle(): Promise<void> {
		await expect(this.syncButton).toHaveText('↻ Sync BGG');
		await expect(this.syncButton).toBeEnabled();
	}

	async sync(): Promise<void> {
		const finished = this.page.waitForResponse((response) => response.url().endsWith('/api/sync/bgg'));
		await this.syncButton.click();
		await finished;
		await this.page.locator('#btn-sync-bgg:not([disabled])').waitFor();
	}

	/** Removes the game through its page, from its card on the Shelf. */
	async remove(name: string): Promise<void> {
		await this.openInfo(name);
		await this.gamePage.remove();
	}

	/** Removes an owned expansion through its own page, from the open base game page. It ends on the Shelf. */
	async removeExpansion(name: string): Promise<void> {
		await this.gamePage.openOwnedExpansion(name);
		await this.gamePage.remove();
	}

	/** Reads the bounding box of an element that is on the page. */
	async box(locator: Locator): Promise<Box> {
		const box = await locator.boundingBox();
		if (!box) {
			throw new Error('The element has no bounding box');
		}
		return { top: box.y, bottom: box.y + box.height, left: box.x, right: box.x + box.width, width: box.width };
	}

	async filter(text: string): Promise<void> {
		await this.shelfSearch.fill(text);
	}

	async clearFilter(): Promise<void> {
		await this.shelfSearch.fill('');
	}
}
