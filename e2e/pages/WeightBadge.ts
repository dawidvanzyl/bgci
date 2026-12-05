import { type Locator } from '@playwright/test';

/** The weight badge inside a game card or inside the hero of the Info dialog, with its tooltip. */
export class WeightBadge {
	readonly badge: Locator;
	readonly tooltip: Locator;

	constructor(scope: Locator) {
		this.badge = scope.getByTestId('weight-badge');
		this.tooltip = scope.getByTestId('weight-tooltip');
	}
}
