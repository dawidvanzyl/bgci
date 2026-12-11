import { type Locator, type Page } from '@playwright/test';
import { expect } from '../fixtures/expect';
import { GamePage } from './GamePage';
import { PulsePage } from './PulsePage';

/** The fields of the Add by hand form. */
export interface GameDetails {
	name: string;
	year?: string;
	playTime?: string;
	minPlayers?: string;
	maxPlayers?: string;
	weight?: string;
}

export type FormField = keyof GameDetails;

const fieldIds: Record<FormField, string> = {
	name: 'field-name',
	year: 'field-year',
	playTime: 'field-time',
	minPlayers: 'field-min-players',
	maxPlayers: 'field-max-players',
	weight: 'field-weight',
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
	/** Sync now, on Pulse. */
	readonly syncButton: Locator;
	/** Import from BGG, in the empty state of the Shelf. */
	readonly importButton: Locator;
	private readonly pulse: PulsePage;
	/** Every card of the Shelf. */
	readonly cards: Locator;
	readonly noMatchState: Locator;
	/** The page of the open game. */
	readonly gamePage: GamePage;
	readonly statusBanner: Locator;
	/** The callout of a refused add, on Find. */
	readonly refusal: Locator;
	/** The callout of a BGG search with no result, on Find. */
	readonly noMatch: Locator;
	/** The Find tab. The hidden Shelf keeps its own elements in the DOM, so every Find locator is scoped to it. */
	private readonly findRoot: Locator;
	private readonly findSearch: Locator;
	private readonly manualForm: Locator;
	private readonly shelfSearch: Locator;

	constructor(private readonly page: Page) {
		this.emptyState = page.getByTestId('state-empty');
		this.pulse = new PulsePage(page);
		this.syncButton = this.pulse.syncNow;
		this.importButton = page.locator('#page-shelf').getByTestId('empty-sync');
		this.cards = page.getByTestId(/^game-card-/);
		this.noMatchState = page.getByTestId('state-no-match');
		this.gamePage = new GamePage(page);
		this.statusBanner = page.getByTestId('banner-unreachable');
		this.findRoot = page.getByTestId('find-page');
		this.findSearch = this.findRoot.getByTestId('find-search');
		this.manualForm = this.findRoot.getByTestId('manual-form');
		this.refusal = this.findRoot.getByTestId('add-error');
		this.noMatch = this.findRoot.getByTestId('find-empty');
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

	/** Opens Find from the tab bar and waits for its search box and for the Add by hand form. */
	async openFind(): Promise<void> {
		await this.page.getByTestId('nav-find').click();
		await this.findSearch.waitFor();
		await this.manualForm.waitFor();
	}

	/** Adds a game by hand on Find, with every detail given. It ends on the page of the new game. */
	async addHandGameOnFind(details: GameDetails): Promise<void> {
		await this.openFind();
		await this.fillForm(details);
		await this.findRoot.getByTestId('manual-save').click();
		await this.awaitGamePage(details.name);
	}

	/** Adds a game by hand on Find, goes back to the Shelf, and waits until the game is listed. */
	async addGame(details: GameDetails): Promise<void> {
		await this.addHandGameOnFind(details);
		await this.backToShelf();
		await this.card(details.name).waitFor();
	}

	private async fillForm(details: GameDetails): Promise<void> {
		for (const [field, value] of Object.entries(details) as [FormField, string][]) {
			await this.formField(field).fill(value);
		}
	}

	formField(field: FormField): Locator {
		return this.manualForm.getByTestId(fieldIds[field]);
	}

	private async awaitGamePage(name: string): Promise<void> {
		await this.gamePage.root.getByRole('heading', { level: 1, name, exact: true }).waitFor();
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

	/** Opens the Shelf from the tab bar. */
	async openShelf(): Promise<void> {
		await this.page.getByTestId('nav-shelf').click();
		await this.page.locator('#page-shelf').waitFor();
	}

	/** Opens Pulse from the tab bar and waits for the Pulse page. */
	async openPulse(): Promise<void> {
		await this.pulse.open();
	}

	/** Leaves the open game page through its back link and waits until the page is gone. */
	async backToShelf(): Promise<void> {
		await this.gamePage.backLink.click();
		await this.gamePage.root.waitFor({ state: 'hidden' });
	}

	/**
	 * Adds a BGG expansion from Find, opens its base game from the link of the new page, and waits until the base game
	 * page shows the owned row. The add links the expansion to its base game on the shelf.
	 */
	async addKnownBggExpansion(name: string): Promise<void> {
		await this.importFromBgg(name, name);
		await this.gamePage.parentLink.click();
		await this.gamePage.expansionStatus(name).waitFor();
	}

	/** As `addKnownBggExpansion`, but it waits for no page, because the add may be refused. */
	async tryAddKnownBggExpansion(name: string): Promise<void> {
		await this.tryImportFromBgg(name, name);
	}

	/** The row of the owned expansion on the open base game page. */
	ownedExpansion(name: string): Locator {
		return this.gamePage.knownRow(name);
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

	/** Types the query in the Find search box, and opens Find first if another page shows. */
	async searchBgg(query: string): Promise<void> {
		if (!(await this.findSearch.isVisible())) {
			await this.openFind();
		}
		await this.fillAndAwaitSearch(this.findSearch, query);
	}

	/** The result row of Find with exactly this name. */
	resultRow(name: string): Locator {
		return this.findRoot.getByTestId(/^result-\d+$/).filter({ has: this.page.getByText(name, { exact: true }) });
	}

	/** The Add button of the result row with exactly this name. */
	addResultButton(name: string): Locator {
		return this.resultRow(name).getByTestId(/^add-result-/);
	}

	/** Searches BGG and clicks Add on the named result. It waits for no page, because the add may be refused. */
	async tryImportFromBgg(query: string, name: string): Promise<void> {
		await this.searchBgg(query);
		await this.addResultButton(name).click();
	}

	/** Adds the named result of a BGG search. It ends on the page of the new game. */
	async importFromBgg(query: string, name: string): Promise<void> {
		await this.tryImportFromBgg(query, name);
		await this.awaitGamePage(name);
	}

	// The sync helpers use Sync now on Pulse and end on the Shelf. The sync goes on while the owner changes tabs.

	/** Clicks Sync now. */
	async clickSyncBgg(): Promise<void> {
		await this.openPulse();
		await this.syncButton.click();
		await this.openShelf();
	}

	/**
	 * Clicks Sync now, waits until the sync request has answered, and then until the page takes its next step: a second
	 * status check, or a reload of the games. So a check that follows sees what the page does after the answer.
	 */
	async clickSyncBggAndAwaitNextStep(): Promise<void> {
		await this.openPulse();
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
		await this.openShelf();
	}

	/** Sync now shows its progress label and takes no click. */
	async expectSyncRunning(): Promise<void> {
		await this.openPulse();
		await Promise.all([expect(this.syncButton).toHaveText('Syncing…'), expect(this.syncButton).toBeDisabled()]);
		await this.openShelf();
	}

	/** Sync now is back to its idle label and takes a click again. */
	async expectSyncIdle(): Promise<void> {
		await this.openPulse();
		await expect(this.syncButton).toHaveText('Sync now');
		await expect(this.syncButton).toBeEnabled();
		await this.openShelf();
	}

	/** Clicks Sync now and waits until the sync has ended. */
	async sync(): Promise<void> {
		await this.openPulse();
		const finished = this.page.waitForResponse((response) => response.url().endsWith('/api/sync/bgg'));
		await this.syncButton.click();
		await finished;
		await this.pulse.root.getByRole('button', { name: 'Sync now', exact: true, disabled: false }).waitFor();
		await this.openShelf();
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
