import { type Locator, type Page } from '@playwright/test';

export type Fact = 'rating' | 'weight' | 'players' | 'time';

export type EditField = 'name' | 'year' | 'playTime' | 'minPlayers' | 'maxPlayers' | 'weight';

export type EditValues = Partial<Record<EditField, string>>;

const editFieldIds: Record<EditField, string> = {
	name: 'field-name',
	year: 'field-year',
	playTime: 'field-time',
	minPlayers: 'field-min-players',
	maxPlayers: 'field-max-players',
	weight: 'field-weight',
};

export const editFields = Object.keys(editFieldIds) as EditField[];

/**
 * The page of one game, on the desktop and on the phone layout. The hidden Shelf keeps its own elements in the DOM, so
 * every locator is scoped to the game page section, and the locators of a sheet to the sheet root.
 */
export class GamePage {
	readonly root: Locator;
	readonly heading: Locator;
	readonly backLink: Locator;
	readonly parentLink: Locator;
	/** Phone: the line of a base game with its expansion count. */
	readonly baseLine: Locator;
	readonly status: Locator;
	readonly pendingCallout: Locator;
	readonly failedCallout: Locator;
	readonly freshness: Locator;
	/** Desktop buttons. On a phone the same actions are in the actions sheet. */
	readonly editButton: Locator;
	readonly removeButton: Locator;
	/** Phone: the button of the back bar that opens the actions sheet. */
	readonly actionsButton: Locator;
	readonly actionsSheet: Locator;
	readonly editSheet: Locator;
	readonly saveEditButton: Locator;
	readonly cancelEditButton: Locator;
	readonly editError: Locator;
	readonly removeSheet: Locator;
	readonly confirmRemoveButton: Locator;
	readonly keepButton: Locator;
	readonly removeError: Locator;
	readonly goneState: Locator;
	readonly backToShelfButton: Locator;
	readonly expansionsPanel: Locator;
	/** The known expansion rows of the desktop panel, or of the phone list of those not owned. */
	readonly knownRows: Locator;
	readonly addError: Locator;
	readonly searchOffCallout: Locator;
	/** Phone: the section of the owned expansions. */
	readonly ownedSection: Locator;
	/** Phone: the section of the known expansions that are not owned. */
	readonly moreExpansions: Locator;

	constructor(private readonly page: Page) {
		this.root = page.getByTestId('game-page');
		const sheets = page.locator('#game-sheet-root');
		this.heading = this.root.getByRole('heading', { level: 1 });
		this.backLink = this.root.getByTestId('back-shelf');
		this.parentLink = this.root.getByTestId('open-parent');
		this.baseLine = this.root.getByTestId('base-line');
		this.status = this.root.getByTestId('game-status');
		this.pendingCallout = this.root.getByTestId('game-pending');
		this.failedCallout = this.root.getByTestId('game-failed');
		this.freshness = this.root.getByTestId('game-freshness');
		this.editButton = this.root.getByTestId('edit-game');
		this.removeButton = this.root.getByTestId('remove-game');
		this.actionsButton = this.root.getByTestId('game-actions');
		this.actionsSheet = sheets.getByTestId('actions-sheet');
		this.editSheet = sheets.getByTestId('edit-dialog');
		this.saveEditButton = sheets.getByTestId('edit-save');
		this.cancelEditButton = sheets.getByTestId('edit-cancel');
		this.editError = sheets.getByTestId('form-error');
		this.removeSheet = sheets.getByTestId('remove-dialog');
		this.confirmRemoveButton = sheets.getByTestId('confirm-remove');
		this.keepButton = sheets.getByTestId('cancel-remove');
		this.removeError = sheets.getByTestId('remove-error');
		this.goneState = this.root.getByTestId('state-missing');
		this.backToShelfButton = this.root.getByTestId('missing-shelf');
		this.expansionsPanel = this.root.getByTestId('expansions-panel');
		this.knownRows = this.root.getByTestId(/^expansion-\d+$/);
		this.addError = this.root.getByTestId('expansions-error');
		this.searchOffCallout = this.root.getByTestId('expansions-search-off');
		this.ownedSection = this.root.getByTestId('owned-expansions');
		this.moreExpansions = this.root.getByTestId('more-expansions');
	}

	/** Loads the address of the game as a new page load. */
	async goto(id: string): Promise<void> {
		// From an open app, an address that differs only in its hash loads no new document. The blank page forces one.
		await this.page.goto('about:blank');
		await this.page.goto(`/#/game/${id}`);
		await this.page.locator('body[data-ready="true"]').waitFor();
	}

	async reload(): Promise<void> {
		await this.page.reload();
		await this.page.locator('body[data-ready="true"]').waitFor();
	}

	/** The desktop fact or the phone stat tile. */
	fact(name: Fact): Locator {
		return this.root.getByTestId(`fact-${name}`);
	}

	/** Chooses Edit or Remove: the desktop button, or on a phone the action of the actions sheet. */
	private async choose(testId: 'edit-game' | 'remove-game'): Promise<void> {
		if (await this.actionsButton.isVisible()) {
			await this.actionsButton.click();
			await this.actionsSheet.getByTestId(testId).click();
			return;
		}
		await this.root.getByTestId(testId).click();
	}

	async openEdit(): Promise<void> {
		await this.choose('edit-game');
		await this.editSheet.waitFor();
	}

	editField(field: EditField): Locator {
		return this.editSheet.getByTestId(editFieldIds[field]);
	}

	async fillEdit(values: EditValues): Promise<void> {
		for (const [field, value] of Object.entries(values) as [EditField, string][]) {
			await this.editField(field).fill(value);
		}
	}

	async saveEdit(): Promise<void> {
		await this.saveEditButton.click();
		await this.editSheet.waitFor({ state: 'hidden' });
	}

	async cancelEdit(): Promise<void> {
		await this.cancelEditButton.click();
		await this.editSheet.waitFor({ state: 'hidden' });
	}

	/** Removes the open game and waits for the Shelf. */
	async remove(): Promise<void> {
		await this.choose('remove-game');
		await this.confirmRemoveButton.click();
		await this.page.waitForURL(/#\/shelf$/);
	}

	knownRow(name: string): Locator {
		return this.knownRows.filter({ hasText: name });
	}

	/** The row of a known expansion that is in the collection: it has an Open link. */
	ownedKnownRow(name: string): Locator {
		return this.knownRow(name).filter({ has: this.page.getByTestId(/^open-expansion-/) });
	}

	addExpansionButton(name: string): Locator {
		return this.knownRow(name).getByTestId(/^add-expansion-/);
	}

	openExpansionLink(name: string): Locator {
		return this.knownRow(name).getByTestId(/^open-expansion-/);
	}

	expansionStatus(name: string): Locator {
		return this.knownRow(name).getByTestId(/^expansion-status-/);
	}

	/** Opens the page of an owned known expansion from the row of its base game. */
	async openOwnedExpansion(name: string): Promise<void> {
		await this.openExpansionLink(name).click();
		await this.heading.filter({ hasText: name }).waitFor();
	}

	/** Phone: the row of an owned expansion. */
	ownedRow(id: string): Locator {
		return this.root.getByTestId(`owned-${id}`);
	}

	/** Phone: the status dot of an owned expansion row. */
	ownedDot(id: string): Locator {
		return this.root.getByTestId(`owned-dot-${id}`);
	}
}
