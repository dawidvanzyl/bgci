// ── Loading / error helpers ────────────────────────────────
const SPINNER_SVG =
	'<svg class="btn-spinner" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round"><path d="M12 2a10 10 0 0 1 10 10" /></svg>';

export function setButtonLoading(btn, label) {
	btn.disabled = true;
	btn.dataset.originalText = btn.textContent;
	btn.innerHTML = `${SPINNER_SVG}${label}`;
}

export function clearButtonLoading(btn) {
	btn.disabled = false;
	btn.textContent = btn.dataset.originalText;
}

// ── Value helpers ──────────────────────────────────────────
export function esc(str) {
	return String(str ?? '')
		.replace(/&/g, '&amp;')
		.replace(/</g, '&lt;')
		.replace(/>/g, '&gt;')
		.replace(/"/g, '&quot;');
}

export const wholeOrNull = (text) => (Number.isNaN(parseInt(text, 10)) ? null : parseInt(text, 10));
export const decimalOrNull = (text) => (Number.isNaN(parseFloat(text)) ? null : parseFloat(text));
