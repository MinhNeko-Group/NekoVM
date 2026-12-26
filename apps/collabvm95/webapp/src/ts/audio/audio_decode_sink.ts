/// Interface for opus decoding, so we can have multiple implementations of it
export interface IAudioDecodeSink {
	// TODO: eventemitter
	// or even better, why don't we just paint a single buffer
	// we can do this even with the ogg hack i'm pretty sure and it would save memory
	onDecode: ((data: Float32Array[]) => void) | null;

	EnqueueEncodedAudio(data: Uint8Array): void;

	Destroy(): void;

	Reset(): void;
}
