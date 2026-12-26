import { IAudioDecodeSink } from "./audio_decode_sink";
import { DeInterleave } from "./audio_player";

export class WebCodecDecodeSink implements IAudioDecodeSink {
	private decoder: AudioDecoder;
	private timestamp = 0;

	onDecode: ((data: Float32Array[]) => void) | null = null;

	constructor() {
		this.decoder = new AudioDecoder({
			output: this.onAudioOutput.bind(this),
			error: this.onAudioError.bind(this),
		});

		this.Reset();
	}

	private onAudioOutput(data: AudioData) {
		if (data.format !== "f32") {
			console.error("WebCodecs returned an unsupported format: " + data.format);
			return;
		}
		this.timestamp += data.duration;
		let arr = new Float32Array(data.numberOfFrames * data.numberOfChannels);
		data.copyTo(arr, { planeIndex: 0 });
		let planar = DeInterleave(arr, data.numberOfChannels);
		if (this.onDecode) this.onDecode(planar);
	}

	private onAudioError(err: Error) {
		console.error(`Oopsy woopsy, WebCodecs did a uh-oh boingo!! ${err.message}`);
	}

	EnqueueEncodedAudio(data: Uint8Array): void {
		// the webcodecs typings that we're using don't have "transfer" key
		// GRRRRRRRRR this actually infuriates me slightly what the hell
		let chunk = new EncodedAudioChunk({
			type: "key",
			data: data,
			timestamp: 0,
		});
		this.decoder.decode(chunk);
	}

	Destroy(): void {
		this.decoder.close();
		this.timestamp = 0;
	}

	Reset(): void {
		// This is the only state we really have to reset
		this.timestamp = 0;
		this.decoder.reset();
		this.decoder.configure({
			codec: "opus",
			sampleRate: 48000,
			numberOfChannels: 2,
		});
	}
}
