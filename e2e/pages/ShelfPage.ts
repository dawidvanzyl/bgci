import { type Locator, type Page } from '@playwright/test';

export type ShelfMode = 'base' | 'families' | 'expansions';

export type WeightLevelKey = 'apprentice' | 'journeyman' | 'adept' | 'expert' | 'grandmaster';

/** The Shelf tab, in its desktop and its phone layout. */
export class ShelfPage {
	readonly search: Locator;
	readonly count: Locator;
	readonly sortSelect: Locator;
	readonly playersSelect: Locator;
	readonly coversButton: Locator;
	readonly listButton: Locator;
	readonly noMatchState: Locator;
	readonly clearFiltersButton: Locator;
	/** Every expansion group, in page order. */
	readonly expansionGroups: Locator;
	readonly orphanGroup: Locator;
	/** Phone: the Sort and filter button. */
	readonly openFiltersButton: Locator;
	readonly filtersSheet: Locator;
	/** Phone: the primary button of the filter sheet. */
	readonly filtersDoneButton: Locator;
	/** Phone: the button that switches between list and covers. */
	readonly phoneViewButton: Locator;
	readonly familySheet: Locator;
	readonly sheetCloseButton: Locator;
	/** The Shelf tab of the top bar, or of the bottom bar on a phone. */
	readonly shelfTab: Locator;

	constructor(private readonly page: Page) {
		this.search = page.getByTestId('shelf-search');
		this.count = page.getByTestId('shelf-count');
		this.sortSelect = page.getByTestId('shelf-sort');
		this.playersSelect = page.getByTestId('shelf-players');
		this.coversButton = page.getByTestId('view-grid');
		this.listButton = page.getByTestId('view-list');
		this.noMatchState = page.getByTestId('state-no-match');
		this.clearFiltersButton = page.getByTestId('clear-filters');
		this.expansionGroups = page.getByTestId(/^xgroup-(?!base-|count-)/);
		this.orphanGroup = page.getByTestId('xgroup-orphans');
		this.openFiltersButton = page.getByTestId('open-filters');
		this.filtersSheet = page.getByTestId('filters-sheet');
		this.filtersDoneButton = page.getByTestId('filters-done');
		this.phoneViewButton = page.getByTestId('view-toggle');
		this.familySheet = page.getByTestId('family-sheet');
		this.sheetCloseButton = page.getByTestId('sheet-close');
		this.shelfTab = page.getByTestId('nav-shelf');
	}

	async goto(): Promise<void> {
		await this.page.goto('/');
		await this.page.locator('body[data-ready="true"]').waitFor();
	}

	async reload(): Promise<void> {
		await this.page.reload();
		await this.page.locator('body[data-ready="true"]').waitFor();
	}

	/** The card, row or cover of the game. Give a scope to read the one inside a family band or sheet. */
	card(id: string, scope: Page | Locator = this.page): Locator {
		return scope.getByTestId(`game-card-${id}`);
	}

	/** The link of the card, row or cover. It opens the game. */
	cardLink(id: string, scope: Page | Locator = this.page): Locator {
		return scope.getByTestId(`open-game-${id}`);
	}

	/** Every card, row or cover inside the scope. */
	cardsIn(scope: Locator): Locator {
		return scope.getByTestId(/^game-card-/);
	}

	coverFlag(id: string): Locator {
		return this.page.getByTestId(`cover-flag-${id}`);
	}

	statusChip(id: string): Locator {
		return this.page.getByTestId(`status-chip-${id}`);
	}

	/** Phone: the status dot of a row. */
	statusDot(id: string, scope: Page | Locator = this.page): Locator {
		return scope.getByTestId(`status-dot-${id}`);
	}

	expansionCount(baseId: string): Locator {
		return this.page.getByTestId(`expansion-count-${baseId}`);
	}

	expansionRollup(baseId: string): Locator {
		return this.page.getByTestId(`expansion-rollup-${baseId}`);
	}

	miniDot(expansionId: string): Locator {
		return this.page.getByTestId(`mini-dot-${expansionId}`);
	}

	/** Show, Hide expansions, the phone expansion button or the phone cover badge of the base game. */
	familyToggle(baseId: string): Locator {
		return this.page.getByTestId(`toggle-family-${baseId}`);
	}

	/** The family band of the base game, found by its accessible name. */
	familyBand(baseName: string): Locator {
		return this.page.getByRole('region', { name: `${baseName} and its expansions`, exact: true });
	}

	expansionGroup(baseId: string): Locator {
		return this.page.getByTestId(`xgroup-${baseId}`);
	}

	expansionGroupLink(baseId: string): Locator {
		return this.page.getByTestId(`xgroup-base-${baseId}`);
	}

	expansionGroupCount(baseId: string): Locator {
		return this.page.getByTestId(`xgroup-count-${baseId}`);
	}

	modeButton(mode: ShelfMode): Locator {
		return this.page.getByTestId(`mode-${mode}`);
	}

	levelButton(level: WeightLevelKey): Locator {
		return this.page.getByTestId(`chip-level-${level}`);
	}
}
