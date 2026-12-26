const SPECIAL_KEYSYMS = {
	Backspace: 0xff08,
	Tab: 0xff09,
	Enter: 0xff0d,
	Escape: 0xff1b,
	Delete: 0xffff,
	Insert: 0xff63,
	Home: 0xff50,
	End: 0xff57,
	PageUp: 0xff55,
	PageDown: 0xff56,
	ArrowLeft: 0xff51,
	ArrowUp: 0xff52,
	ArrowRight: 0xff53,
	ArrowDown: 0xff54,
	Shift: 0xffe1,
	ShiftLeft: 0xffe1,
	ShiftRight: 0xffe2,
	Control: 0xffe3,
	ControlLeft: 0xffe3,
	ControlRight: 0xffe4,
	Alt: 0xffe9,
	AltLeft: 0xffe9,
	AltRight: 0xffea,
	Meta: 0xffe7,
	MetaLeft: 0xffe7,
	MetaRight: 0xffe8,
	CapsLock: 0xffe5,
	NumLock: 0xff7f,
	ScrollLock: 0xff14,
};

export function keyToKeysym(event) {
	const key = event.key;
	if (!key) return 0;

	if (SPECIAL_KEYSYMS[key]) return SPECIAL_KEYSYMS[key];
	if (SPECIAL_KEYSYMS[event.code]) return SPECIAL_KEYSYMS[event.code];

	if (key.length === 1) {
		return key.charCodeAt(0);
	}

	if (key.startsWith("F")) {
		const num = parseInt(key.substring(1), 10);
		if (num >= 1 && num <= 12) {
			return 0xffbe + (num - 1);
		}
	}

	return 0;
}
