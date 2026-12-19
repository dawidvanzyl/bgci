import { type Locator, type Page } from '@playwright/test';

export type YoursCell = BggCell;

export type BggCell = 'rating' | 'weight' | 'players' | 'age';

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
	/** The section of the BGG table. A game added by hand has none. */
	readonly bggTable: Locator;
	/** The column headings of the BGG table. */
	readonly bggHeadings: Locator;
	/** The section of the Yours table, or of the line with no values. A game added by hand has none. */
	readonly yoursSection: Locator;
	/** The Yours table. It is absent while the line with no values shows. */
	readonly yoursTable: Locator;
	/** The column headings of the Yours table. */
	readonly yoursHeadings: Locator;
	/** The line that replaces the Yours table when the owner has none of the four values. */
	readonly yoursEmpty: Locator;
	/** The line under the name: the year and the play time. */
	readonly line: Locator;
	/** The four fact tiles of the earlier design. None of them is in the page any more. */
	readonly factTiles: Locator;
	/** Phone: the line of a base game with its expansion count. */
	readonly baseLine: Locator;
	readonly status: Locator;
	readonly pendingCallout: Locator;
	readonly failedCallout: Locator;
	readonly freshness: Locator;
	/** Desktop buttons. On a phone the same actions are in the actions sheet. */
	readonly editButton: Locator;
	/** A BGG game cannot be edited, so it has this link in place of Edit. */
	readonly viewOnBggLink: Locator;
	/** The block of designers, artists and publishers. A game without credits has none. */
	readonly credits: Locator;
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
	/** Desktop: the panel of the owned expansions. It shows only when the base game owns one. */
	readonly expansionsPanel: Locator;
	/** Desktop: the owned expansion rows of the panel. */
	readonly knownRows: Locator;
	/** Phone: the section of the owned expansions. */
	readonly ownedSection: Locator;
	/** The control of the Rating cell with a rating: `Change`. */
	readonly ratingChange: Locator;
	/** The control of the Rating cell with no rating: `+ Add yours`. */
	readonly ratingAdd: Locator;
	/** The chip of the Rating cell while its send waits. */
	readonly ratingChip: Locator;
	/** The page callout of a failed owner value send. */
	readonly valuesFailed: Locator;
	/** The page callout of owner value sends that wait for BGG. */
	readonly valuesPending: Locator;
	/** `Retry now` in the page callout. */
	readonly valuesRetry: Locator;
	/** `Cancel send` or `Cancel clear` in the page callout. */
	readonly valuesCancel: Locator;
	/** The pend callout of the rating sheet. */
	readonly ratingSendPending: Locator;
	/** The fail callout of the rating sheet. */
	readonly ratingSendFailed: Locator;
	/** `Retry now` in the rating sheet. */
	readonly ratingRetry: Locator;
	/** `Cancel send` in the rating sheet. It is not the Cancel of the sheet. */
	readonly ratingCancelSend: Locator;
	/** The control of the Weight cell with a weight vote: `Change`. */
	readonly weightChange: Locator;
	/** The control of the Weight cell with no weight vote: `+ Add yours`. */
	readonly weightAdd: Locator;
	/** The chip of the Weight cell while its send waits or after it failed. */
	readonly weightChip: Locator;
	/** The weight sheet: the desktop modal or the phone bottom sheet. */
	readonly weightSheet: Locator;
	/** The group of the five level buttons. */
	readonly weightGroup: Locator;
	readonly weightSave: Locator;
	/** Desktop only. */
	readonly weightCancel: Locator;
	readonly weightClear: Locator;
	/** Phone: the close button of the bottom sheet. It cancels. */
	readonly weightClose: Locator;
	/** The control of the Age cell with an age vote: `Change`. */
	readonly ageChange: Locator;
	/** The control of the Age cell with no age vote: `+ Add yours`. */
	readonly ageAdd: Locator;
	/** The chip of the Age cell while its send waits or after it failed. */
	readonly ageChip: Locator;
	/** The age sheet: the desktop modal or the phone bottom sheet. */
	readonly ageSheet: Locator;
	/** The group of the twelve age buttons. */
	readonly ageGroup: Locator;
	/** The note of the box age in the age sheet. */
	readonly ageBoxNote: Locator;
	readonly ageSave: Locator;
	/** Desktop only. */
	readonly ageCancel: Locator;
	readonly ageClear: Locator;
	/** Phone: the close button of the bottom sheet. It cancels. */
	readonly ageClose: Locator;
	/** The `Add yours` button of the line with no values. */
	readonly yoursAdd: Locator;
	/** The rating sheet: the desktop modal or the phone bottom sheet. */
	readonly ratingSheet: Locator;
	readonly ratingValue: Locator;
	readonly ratingHalf: Locator;
	readonly ratingSave: Locator;
	/** Desktop only. */
	readonly ratingCancel: Locator;
	readonly ratingClear: Locator;
	/** Phone: the close button of the bottom sheet. It cancels. */
	readonly ratingClose: Locator;

	constructor(private readonly page: Page) {
		this.root = page.getByTestId('game-page');
		const sheets = page.locator('#game-sheet-root');
		this.heading = this.root.getByRole('heading', { level: 1 });
		this.backLink = this.root.getByTestId('back-shelf');
		this.parentLink = this.root.getByTestId('open-parent');
		this.bggTable = this.root.getByTestId('bgg-table');
		this.bggHeadings = this.bggTable.getByRole('columnheader');
		this.yoursSection = this.root.getByTestId('yours-section');
		this.yoursTable = this.root.getByTestId('yours-table');
		this.yoursHeadings = this.yoursSection.getByRole('columnheader');
		this.yoursEmpty = this.root.getByTestId('yours-empty');
		this.line = this.root.getByTestId('game-line');
		this.factTiles = this.root.getByTestId(/^fact-(rating|weight|players|time)$/);
		this.baseLine = this.root.getByTestId('base-line');
		this.status = this.root.getByTestId('game-status');
		this.pendingCallout = this.root.getByTestId('game-pending');
		this.failedCallout = this.root.getByTestId('game-failed');
		this.freshness = this.root.getByTestId('game-freshness');
		this.editButton = this.root.getByTestId('edit-game');
		this.viewOnBggLink = this.root.getByTestId('view-on-bgg');
		this.credits = this.root.getByTestId('credits');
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
		this.knownRows = this.root.getByTestId(/^expansion-[0-9a-f-]{36}$/);
		this.ownedSection = this.root.getByTestId('owned-expansions');
		this.ratingChange = this.root.getByTestId('yours-rating-change');
		this.ratingAdd = this.root.getByTestId('yours-rating-add');
		this.ratingChip = this.root.getByTestId('yours-rating-chip');
		this.yoursAdd = this.root.getByTestId('yours-add');
		this.weightChange = this.root.getByTestId('yours-weight-change');
		this.weightAdd = this.root.getByTestId('yours-weight-add');
		this.weightChip = this.root.getByTestId('yours-weight-chip');
		this.valuesFailed = this.root.getByTestId('values-failed');
		this.valuesPending = this.root.getByTestId('values-pending');
		this.valuesRetry = this.root.getByTestId('values-retry');
		this.valuesCancel = this.root.getByTestId('values-cancel');
		this.ratingSheet = sheets.getByTestId('rating-sheet');
		this.ratingValue = this.ratingSheet.getByTestId('rating-value');
		this.ratingHalf = this.ratingSheet.getByTestId('rating-half');
		this.ratingSave = this.ratingSheet.getByTestId('rating-save');
		this.ratingCancel = this.ratingSheet.getByTestId('rating-cancel');
		this.ratingClear = this.ratingSheet.getByTestId('rating-clear');
		this.ratingClose = this.ratingSheet.getByTestId('sheet-close');
		this.weightSheet = sheets.getByTestId('weight-sheet');
		this.weightGroup = this.weightSheet.getByRole('group', { name: 'Your weight vote' });
		this.weightSave = this.weightSheet.getByTestId('weight-save');
		this.weightCancel = this.weightSheet.getByTestId('weight-cancel');
		this.weightClear = this.weightSheet.getByTestId('weight-clear');
		this.weightClose = this.weightSheet.getByTestId('sheet-close');
		this.ageChange = this.root.getByTestId('yours-age-change');
		this.ageAdd = this.root.getByTestId('yours-age-add');
		this.ageChip = this.root.getByTestId('yours-age-chip');
		this.ageSheet = sheets.getByTestId('age-sheet');
		this.ageGroup = this.ageSheet.getByRole('group', { name: 'Age', exact: true });
		this.ageBoxNote = this.ageSheet.getByTestId('age-box-note');
		this.ageSave = this.ageSheet.getByTestId('age-save');
		this.ageCancel = this.ageSheet.getByTestId('age-cancel');
		this.ageClear = this.ageSheet.getByTestId('age-clear');
		this.ageClose = this.ageSheet.getByTestId('sheet-close');
		this.ratingSendPending = this.ratingSheet.getByTestId('rating-send-pending');
		this.ratingSendFailed = this.ratingSheet.getByTestId('rating-send-failed');
		this.ratingRetry = this.ratingSheet.getByTestId('rating-retry');
		this.ratingCancelSend = this.ratingSheet.getByTestId('rating-cancel-send');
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

	/** The credit row of a role: its label and names. */
	credit(role: 'designers' | 'artists' | 'publishers'): Locator {
		return this.root.getByTestId(`credit-${role}`);
	}

	/** The value cell of the BGG table. */
	bggCell(key: BggCell): Locator {
		return this.root.getByTestId(`bgg-${key}`);
	}

	/** The value cell of the Yours table. */
	yoursCell(key: YoursCell): Locator {
		return this.root.getByTestId(`yours-${key}`);
	}

	/** The note under the value of a cell of the BGG table. */
	bggNote(key: BggCell): Locator {
		return this.root.getByTestId(`bgg-${key}-note`);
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

	/** The whole number button of the rating sheet, 1 to 10. */
	ratingWhole(n: number): Locator {
		return this.ratingSheet.getByTestId(`rating-whole-${n}`);
	}

	/** Opens the rating sheet from `Change`, or from `+ Add yours` when the game has no rating. */
	async openRatingSheet(): Promise<void> {
		await this.ratingChange.or(this.ratingAdd).first().waitFor();
		if (await this.ratingChange.isVisible()) {
			await this.ratingChange.click();
		} else {
			await this.ratingAdd.click();
		}
		await this.ratingSheet.waitFor();
	}

	async pickWhole(n: number): Promise<void> {
		await this.ratingWhole(n).click();
	}

	async toggleHalf(): Promise<void> {
		await this.ratingHalf.click();
	}

	async saveRating(): Promise<void> {
		await this.ratingSave.click();
		await this.ratingSheet.waitFor({ state: 'hidden' });
	}

	async clearRating(): Promise<void> {
		await this.ratingClear.click();
		await this.ratingSheet.waitFor({ state: 'hidden' });
	}

	/** Cancel on the desktop, the close button on a phone. */
	async cancelRating(): Promise<void> {
		if (await this.ratingCancel.isVisible()) {
			await this.ratingCancel.click();
		} else {
			await this.ratingClose.click();
		}
		await this.ratingSheet.waitFor({ state: 'hidden' });
	}

	/** The five level buttons of the weight sheet, in order. */
	get weightLevels(): Locator {
		return this.weightGroup.getByRole('button');
	}

	/** The level button of the weight sheet, 1 to 5. */
	weightLevel(n: number): Locator {
		return this.weightSheet.getByTestId(`weight-level-${n}`);
	}

	/** Opens the weight sheet from `Change`, or from `+ Add yours` when the game has no weight vote. */
	async openWeightSheet(): Promise<void> {
		await this.weightChange.or(this.weightAdd).first().waitFor();
		if (await this.weightChange.isVisible()) {
			await this.weightChange.click();
		} else {
			await this.weightAdd.click();
		}
		await this.weightSheet.waitFor();
	}

	async pickLevel(n: number): Promise<void> {
		await this.weightLevel(n).click();
	}

	async saveWeight(): Promise<void> {
		await this.weightSave.click();
		await this.weightSheet.waitFor({ state: 'hidden' });
	}

	async clearWeightVote(): Promise<void> {
		await this.weightClear.click();
		await this.weightSheet.waitFor({ state: 'hidden' });
	}

	/** Cancel on the desktop, the close button on a phone. */
	async cancelWeightSheet(): Promise<void> {
		if (await this.weightCancel.isVisible()) {
			await this.weightCancel.click();
		} else {
			await this.weightClose.click();
		}
		await this.weightSheet.waitFor({ state: 'hidden' });
	}

	/** The twelve age buttons of the age sheet, in order. */
	get ageButtons(): Locator {
		return this.ageGroup.getByRole('button');
	}

	/** The age button of the age sheet, such as 10. */
	ageButton(n: number): Locator {
		return this.ageSheet.getByTestId(`age-value-${n}`);
	}

	/** Opens the age sheet from `Change`, or from `+ Add yours` when the game has no age vote. */
	async openAgeSheet(): Promise<void> {
		await this.ageChange.or(this.ageAdd).first().waitFor();
		if (await this.ageChange.isVisible()) {
			await this.ageChange.click();
		} else {
			await this.ageAdd.click();
		}
		await this.ageSheet.waitFor();
	}

	async pickAge(n: number): Promise<void> {
		await this.ageButton(n).click();
	}

	async saveAge(): Promise<void> {
		await this.ageSave.click();
		await this.ageSheet.waitFor({ state: 'hidden' });
	}

	async clearAgeVote(): Promise<void> {
		await this.ageClear.click();
		await this.ageSheet.waitFor({ state: 'hidden' });
	}

	/** Cancel on the desktop, the close button on a phone. */
	async cancelAgeSheet(): Promise<void> {
		if (await this.ageCancel.isVisible()) {
			await this.ageCancel.click();
		} else {
			await this.ageClose.click();
		}
		await this.ageSheet.waitFor({ state: 'hidden' });
	}

	/** Picks `Retry now` in the page callout. */
	async retryNow(): Promise<void> {
		await this.valuesRetry.click();
	}

	/** Picks `Cancel send` (or `Cancel clear`) in the page callout and waits until the callout is gone. */
	async cancelSend(): Promise<void> {
		await this.valuesCancel.click();
		await this.valuesFailed.waitFor({ state: 'hidden' });
	}

	/** Picks `Cancel send` in the open rating sheet and waits until the sheet is closed. */
	async cancelSendInSheet(): Promise<void> {
		await this.ratingCancelSend.click();
		await this.ratingSheet.waitFor({ state: 'hidden' });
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
