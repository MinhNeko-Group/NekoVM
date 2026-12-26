import { IAudioDecodeSink } from "./audio_decode_sink";
import { CreateAudioDecodeSink } from "./audio_decode_sink_factory";

const AudioContext = window.AudioContext;

export function DeInterleave(interleaved: Float32Array, channels: number): Float32Array[] {
	let out: Float32Array[] = [];
	let length = interleaved.length / channels;
	for (let channel = 0; channel < channels; channel++) {
		let audioData = new Float32Array(length);
		out.push(audioData);
		let offset = channel;
		for (let i = 0; i < length; i++) {
			audioData[i] = interleaved[offset];
			offset += channels;
		}
	}
	return out;
}

/// Audio player.
export class AudioPlayer {
	private decodeSink: IAudioDecodeSink;
	private audioCtx: AudioContext;

	private volumeNode: GainNode;

	private sampleBuffers: Float32Array[] = [];
	private startTime: number = 0;

	private channels = 2;
	private sampleRate = 48000;

	private lastFlush = performance.now();

	constructor() {
		this.audioCtx = new AudioContext({
			latencyHint: "interactive",
			sampleRate: this.sampleRate,
		});

		for (let i = 0; i < this.channels; i++) {
			this.sampleBuffers.push(new Float32Array());
		}

		this.volumeNode = this.audioCtx.createGain();

		let self = this;
		this.decodeSink = CreateAudioDecodeSink();
		if (this.decodeSink !== null)
			this.decodeSink.onDecode = (pcmData) => {
				self.AddPCMChunk(pcmData);
			};

		// connect stuff
		this.volumeNode.connect(this.audioCtx.destination);
	}

	public Destroy() {
		this.Disable();
		this.decodeSink?.Destroy();
	}

	public Enable() {
		this.audioCtx.resume();
		this.startTime = this.audioCtx.currentTime;
	}

	public Disable() {
		this.audioCtx.suspend();
		this.startTime = 0;
	}

	public EnqueueChunk(data: Uint8Array) {
		if (this.audioCtx.state == "suspended") return;
		this.decodeSink?.EnqueueEncodedAudio(data);
	}

	private AddPCMChunk(data: Float32Array[]) {
		for (let channel = 0; channel < this.channels; channel++) {
			let tmp = new Float32Array(this.sampleBuffers[channel].length + data[channel].length);
			tmp.set(this.sampleBuffers[channel], 0);
			tmp.set(data[channel], this.sampleBuffers[channel].length);
			this.sampleBuffers[channel] = tmp;
		}
	}

	/// Call to flush audio data
	public PlayBuffer() {
		this.lastFlush = performance.now();
		if (this.audioCtx.state == "suspended" || !this.sampleBuffers[0].length) return;
		let bufferSource = this.audioCtx.createBufferSource(),
			length = this.sampleBuffers[0].length,
			audioBuffer = this.audioCtx.createBuffer(this.channels, length, this.sampleRate),
			audioData: Float32Array,
			channel;

		for (channel = 0; channel < this.channels; channel++) {
			audioData = audioBuffer.getChannelData(channel);
			audioData.set(this.sampleBuffers[channel]);
		}

		if (this.startTime < this.audioCtx.currentTime) {
			this.startTime = this.audioCtx.currentTime;
		}
		bufferSource.buffer = audioBuffer;
		bufferSource.connect(this.volumeNode);
		bufferSource.start(this.startTime);
		this.startTime += audioBuffer.duration;

		for (channel = 0; channel < this.channels; channel++) {
			this.sampleBuffers[channel] = new Float32Array();
		}
	}

	public SetVolume(volume: number) {
		// The GainNode value has no real cap
		// (it does, but it's the max JS number, and that would.. not be pleasant to listen to.)
		// Instead, we can just convert from 0..100 to 0..1, and feed that in.
		//
		// We don't cross fade it, we snap directly to the user value.
		let vol = volume / 100;
		if (vol > 1) vol = 1;
		if (vol < 0) vol = 0;

		this.volumeNode.gain.value = vol;
	}

	public GetLastFlushTime() {
		return this.lastFlush;
	}
}
