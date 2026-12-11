import { describe, expect, it } from 'vitest';
import { createSheetSlot } from '../src/writeReports.js';

function slotWithPage() {
	const page = { shown: null, drawn: 0 };
	const slot = createSheetSlot({
		show: (sheet) => {
			page.shown = sheet;
			page.drawn += 1;
		},
		clear: () => {
			page.shown = null;
		},
	});
	return { page, slot };
}

describe('the sheet of a write', () => {
	it('stays as it is when its write fails while it is open', { tags: ['165UC12'] }, () => {
		const { page, slot } = slotWithPage();
		const edit = { kind: 'edit' };
		slot.open(edit);

		slot.startWrite().fail();

		expect(page).toEqual({ shown: edit, drawn: 1 });
		expect(edit.busy).toBe(false);
	});

	it('comes back when its write fails after a new address or layout closed it', { tags: ['165UC12'] }, () => {
		const { page, slot } = slotWithPage();
		const edit = { kind: 'edit' };
		slot.open(edit);
		const write = slot.startWrite();
		slot.close();

		write.fail();

		expect(page.shown).toBe(edit);
		expect(slot.current()).toBe(edit);
	});

	it('replaces a sheet that was opened in the meantime when its write fails', { tags: ['165UC12'] }, () => {
		const { page, slot } = slotWithPage();
		const edit = { kind: 'edit' };
		slot.open(edit);
		const write = slot.startWrite();
		slot.close();
		slot.open({ kind: 'actions' });

		write.fail();

		expect(page.shown).toBe(edit);
	});

	it('closes when its write succeeds', { tags: ['165UC12'] }, () => {
		const { page, slot } = slotWithPage();
		slot.open({ kind: 'remove' });

		slot.startWrite().succeed();

		expect(page.shown).toBeNull();
		expect(slot.current()).toBeNull();
	});

	it('leaves a later sheet open when its write succeeds after it was closed', { tags: ['165UC12'] }, () => {
		const { page, slot } = slotWithPage();
		slot.open({ kind: 'edit' });
		const write = slot.startWrite();
		slot.close();
		const later = { kind: 'actions' };
		slot.open(later);

		write.succeed();

		expect(page.shown).toBe(later);
	});

	it('cannot be dismissed by the owner while its write runs', { tags: ['165UC12'] }, () => {
		const { page, slot } = slotWithPage();
		const remove = { kind: 'remove' };
		slot.open(remove);
		slot.startWrite();

		slot.dismiss();

		expect(page.shown).toBe(remove);
	});

	it('can be dismissed when no write runs', { tags: ['165UC12'] }, () => {
		const { page, slot } = slotWithPage();
		slot.open({ kind: 'edit' });

		slot.dismiss();

		expect(page.shown).toBeNull();
	});
});
