export class FrameRenderer {
	constructor({ getCanvas, onResize }) {
		this.getCanvas = getCanvas;
		this.onResize = onResize;
		this.queue = Promise.resolve();
		this.epoch = 0;
	}

	reset() {
		this.epoch++;
		this.queue = Promise.resolve();
	}

	resize(width, height) {
		const canvas = this.getCanvas();
		if (!canvas || width <= 0 || height <= 0) {
			return false;
		}

		canvas.width = width;
		canvas.height = height;
		this.reset();
		this.onResize?.(width, height);
		return true;
	}

	drawFrame(msg, isCurrentFrame) {
		let epoch = this.epoch;
		this.queue = this.queue
			.catch(() => {})
			.then(async () => {
				if (epoch !== this.epoch || !isCurrentFrame(msg)) {
					return;
				}

				const canvas = this.getCanvas();
				if (!canvas) return;

				if (canvas.width === 0 || canvas.height === 0) {
					this.resize(msg.width + msg.x, msg.height + msg.y);
					epoch = this.epoch;
				}

				const ctx = canvas.getContext("2d");
				if (!ctx) return;

				const img = await loadFrameImage(msg.dataUrl);
				if (epoch !== this.epoch || !isCurrentFrame(msg)) {
					return;
				}

				ctx.drawImage(img, msg.x, msg.y, msg.width, msg.height);
			});
	}
}

function loadFrameImage(dataUrl) {
	return new Promise((resolve, reject) => {
		const img = new Image();
		img.onload = () => resolve(img);
		img.onerror = reject;
		img.src = dataUrl;
	});
}
