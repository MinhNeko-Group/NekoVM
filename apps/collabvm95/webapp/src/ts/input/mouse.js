export function getVncMouseEvent(canvas, event) {
	const rect = canvas.getBoundingClientRect();
	const scaleX = canvas.width / rect.width;
	const scaleY = canvas.height / rect.height;

	return {
		x: clamp(Math.floor((event.clientX - rect.left) * scaleX), 0, canvas.width - 1),
		y: clamp(Math.floor((event.clientY - rect.top) * scaleY), 0, canvas.height - 1),
		buttons: getVncButtonMask(event.buttons ?? 0),
	};
}

export function getVncMouseReleaseEvent() {
	return {
		x: 0,
		y: 0,
		buttons: 0,
	};
}

function getVncButtonMask(rawButtons) {
	let buttons = 0;
	if (rawButtons & 1) buttons |= 1; // left
	if (rawButtons & 2) buttons |= 4; // right
	if (rawButtons & 4) buttons |= 2; // middle
	return buttons;
}

function clamp(value, min, max) {
	return Math.max(min, Math.min(max, value));
}
