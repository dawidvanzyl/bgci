import { type Locator } from '@playwright/test';

/** The History line of one owned expansion row, and the table that it opens. */
export class ExpansionHistory {
	readonly description: Locator;
	readonly bggLink: Locator;
	readonly line: Locator;
	readonly table: Locator;
	readonly columns: Locator;
	readonly rows: Locator;
	readonly charts: Locator;

	constructor(readonly row: Locator) {
		this.description = row.locator('.exp-detail-desc');
		this.bggLink = row.getByRole('link', { name: 'View on BGG' });
		this.line = row.getByTestId('history-line');
		this.table = row.getByTestId('history-table');
		this.columns = this.table.locator('th');
		this.rows = this.table.locator('tbody tr');
		this.charts = row.getByTestId('history-chart');
	}

	/** Opens the details of the row through its own toggle. The History line has a toggle of its own. */
	async expand(): Promise<void> {
		await this.row.getByRole('button', { name: 'Toggle details' }).click();
	}
}
