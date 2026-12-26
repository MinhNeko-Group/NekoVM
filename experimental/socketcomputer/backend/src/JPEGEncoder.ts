import * as jpeg from '@socketcomputer/jpeg-rs';
import { Size, Rect } from '@computernewb/superqemu';

let gJpegQuality = 20;

export class JPEGEncoder {
	static SetQuality(quality: number) {
		gJpegQuality = quality;
	}

	static async Encode(canvas: Buffer, displaySize: Size, rect: Rect): Promise<Buffer> {
		let offset = (rect.y * displaySize.width + rect.x) * 4;
		return jpeg.jpegEncode({
			width: rect.width,
			height: rect.height,
			stride: displaySize.width,
			quality: gJpegQuality,
			buffer: canvas.subarray(offset)
		});
	}
}
