import { tipPlacement } from './weightLevels.js';

export function horizontalBounds(element) {
	const viewportRight = document.documentElement.clientWidth;
	const modal = element.closest('.modal');
	if (!modal) return { boundLeft: 0, boundRight: viewportRight };
	const box = modal.getBoundingClientRect();
	return { boundLeft: Math.max(0, box.left), boundRight: Math.min(viewportRight, box.right) };
}

function placeTip(host) {
	// An open host hides its tip, so there is no width to measure
	if (host.classList.contains('is-open')) return;
	const tip = host.querySelector(':scope > .tip');
	if (!tip || tip.hasAttribute('data-tip-static')) return;
	tip.classList.remove('tip-start', 'tip-end');
	const trigger = host.getBoundingClientRect();
	const placement = tipPlacement({
		triggerLeft: trigger.left,
		triggerRight: trigger.right,
		tipWidth: tip.offsetWidth,
		...horizontalBounds(host),
	});
	if (placement !== 'center') tip.classList.add(`tip-${placement}`);
}

const hostOf = (e) => e.target.closest?.('.tip-host');

function onEnter(e) {
	const host = hostOf(e);
	if (host) placeTip(host);
}

function onLeave(e) {
	const host = hostOf(e);
	if (host && !host.contains(e.relatedTarget)) host.classList.remove('tip-dismissed');
}

function onKeydown(e) {
	if (e.key !== 'Escape') return;
	document
		.querySelectorAll('.tip-host:hover, .tip-host:focus-within')
		.forEach((host) => host.classList.add('tip-dismissed'));
}

export function initTooltips() {
	document.addEventListener('mouseover', onEnter);
	document.addEventListener('focusin', onEnter);
	document.addEventListener('mouseout', onLeave);
	document.addEventListener('focusout', onLeave);
	document.addEventListener('keydown', onKeydown);
}
