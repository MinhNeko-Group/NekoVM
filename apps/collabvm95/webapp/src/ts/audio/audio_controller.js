import { AudioPlayer } from "./audio_player";

export class AudioController {
	constructor({ flushIntervalMs = 100 } = {}) {
		this.flushIntervalMs = flushIntervalMs;
		this.player = null;
		this.supported = true;
		this.error = null;
	}

	async enable(volume) {
		if (!this.player) {
			this.player = await this.createPlayer();
			this.supported = !!this.player;
		}

		if (!this.player) {
			return false;
		}

		this.player.SetVolume(volume);
		this.player.Enable();
		this.error = null;
		return true;
	}

	disable() {
		this.player?.Disable();
	}

	destroy() {
		this.player?.Destroy();
		this.player = null;
	}

	setVolume(volume) {
		this.player?.SetVolume(volume);
	}

	handleFrame(base64) {
		if (!this.player) {
			return true;
		}

		try {
			const data = base64ToBytes(base64 || "");
			this.player.EnqueueChunk(data);
			if (performance.now() - this.player.GetLastFlushTime() > this.flushIntervalMs) {
				this.player.PlayBuffer();
			}
			this.error = null;
			return true;
		} catch (err) {
			this.error = "audio decode error";
			return false;
		}
	}

	async createPlayer() {
		return new AudioPlayer();
	}
}

function base64ToBytes(base64) {
	if (!base64) return new Uint8Array();
	const bin = atob(base64);
	const bytes = new Uint8Array(bin.length);
	for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
	return bytes;
}
