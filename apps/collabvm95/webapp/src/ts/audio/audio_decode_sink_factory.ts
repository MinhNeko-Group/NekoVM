import { IAudioDecodeSink } from "./audio_decode_sink";
import { LibopusDecodeSink } from "./libopus_decode_sink";
import { WebCodecDecodeSink } from "./webcodec_decode_sink";

/// Creates a new audio decode sink. The implementation created will depend on the browser's
/// current feature set.
export function CreateAudioDecodeSink(): IAudioDecodeSink {
	if (typeof AudioDecoder !== "undefined") {
		// Ideally speaking, we should be doing something like:
		//AudioDecoder.isConfigSupported({
		//	codec: "opus",
		//	numberOfChannels: 2,
		//	sampleRate: 48000,
		//});
		// The only problems are:
		// - This is currently always true for Chrom{e|ium}, so there's no real point to checking
		// - AudioDecoder.isConfigSupported returns a promise, which would require making this async
		// So we just assume opus works. If it doesn't oh well.
		console.log("Using WebCodecs for audio decoding");
		return new WebCodecDecodeSink();
	}
	// OggContainerDecodeSink is FUCKED beyond all recognition, for some reason.
	//return new OggContainerDecodeSink(audioCtx);
	console.log("Using libopus (wasm) for audio decoding");
	return new LibopusDecodeSink();
}
