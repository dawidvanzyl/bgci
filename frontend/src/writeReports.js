/**
 * Holds the one open sheet, so that the failure of its write always reaches the owner. `show` puts a sheet on the page
 * and `clear` takes it off.
 */
export function createSheetSlot({ show, clear }) {
	let open = null;

	function close() {
		if (!open) return;
		const closed = open;
		open = null;
		clear(closed);
	}

	return {
		current: () => open,
		open(sheet) {
			open = sheet;
			show(sheet);
		},
		close,
		// A write that is on its way cannot be called back, so the owner cannot put its sheet away
		dismiss() {
			if (!open?.busy) close();
		},
		startWrite() {
			const writing = open;
			writing.busy = true;
			return {
				succeed() {
					if (open === writing) close();
				},
				// A new address or layout may have closed the sheet, so it comes back to say what failed
				fail() {
					writing.busy = false;
					if (open === writing) return;
					close();
					open = writing;
					show(writing);
				},
			};
		},
	};
}

/** Keeps the message about a game whose page is not open until the page of that game is drawn again. */
export function createUnseenMessages() {
	const messages = new Map();
	return {
		keep(gameId, message) {
			messages.set(gameId, message);
		},
		take(gameId) {
			const message = messages.get(gameId) ?? '';
			messages.delete(gameId);
			return message;
		},
	};
}
