import { OpusDecoderSampleRate, OpusDecoderWebWorker } from "opus-decoder";
import { IAudioDecodeSink } from "./audio_decode_sink";

/// An implementation of IAudioDecodeSink that uses libopus compiled to WebAssembly to decode Opus frames.
export class LibopusDecodeSink implements IAudioDecodeSink {
	private decoder: OpusDecoderWebWorker<OpusDecoderSampleRate>;

	onDecode: ((data: Float32Array[]) => void) | null = null;

	constructor() {
		this.decoder = new OpusDecoderWebWorker({
			sampleRate: 48000,
			channels: 2,
		});
	}

	EnqueueEncodedAudio(data: Uint8Array): void {
		(async () => {
			await this.decoder.ready;
			let decoded = await this.decoder.decodeFrame(data);
			if (this.onDecode) this.onDecode(decoded.channelData);
		})();
	}

	Destroy(): void {
		this.decoder.free();
	}

	Reset(): void {
		this.decoder.reset();
	}
}
