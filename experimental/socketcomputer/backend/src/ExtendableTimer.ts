import { EventEmitter } from 'node:events';

// TODO: Second granualarity. (nvm this is fine for socket2..)

const kMinute = 60 * 1000;

export class ExtendableTimer extends EventEmitter {
	private timeout: NodeJS.Timeout;
	private iterationcount: number = 0;
	private time: number;

	constructor(baseTimeMin: number) {
		super();
		this.time = baseTimeMin;
	}

	private Arm() {
		this.timeout = setTimeout(() => {
			this.iterationcount--;
			if (this.iterationcount == 1) {
				this.emit('expiry-near');
			} else if (this.iterationcount == 0) {
				return this.emit('expired');
			}
			this.Arm();
		}, kMinute);
	}

	Start() {
		this.iterationcount = this.time;
		clearTimeout(this.timeout);
		this.Arm();
	}

	Stop() {
		this.iterationcount = 0;
		clearTimeout(this.timeout);
		this.emit('expired');
	}

	Extend() {
		this.iterationcount = this.time;
		clearTimeout(this.timeout);
		this.Arm();
	}
}
