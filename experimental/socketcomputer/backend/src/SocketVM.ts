import { EventEmitter } from 'node:events';
import { TurnQueue, UserTimeTuple, kTurnTimeSeconds } from './TurnQueue.js';
import { VMUser } from './VMUser.js';
import { VMState } from '@computernewb/superqemu';

import { QemuVMShim } from './qemu/qemu_vm.js';

import { ExtendableTimer } from './ExtendableTimer.js';
import { kMaxUserNameLength } from '@socketcomputer/shared';

import * as Shared from '@socketcomputer/shared';
import pino from 'pino';
import { JPEGEncoder } from './JPEGEncoder.js';
import { Rect, Size, VMDisplay } from './display/types.js';

let sleep = (ms: number) => new Promise<void>((r, rj) => setTimeout(() => r(), ms));

export class SocketVM extends EventEmitter {
	private vm;
	private display: VMDisplay | null = null;

	private timer: ExtendableTimer = new ExtendableTimer(15);
	private users: Array<VMUser> = [];
	private queue: TurnQueue = new TurnQueue();

	private logger = pino({
		name: 'Sc2VM'
	});

	constructor(vm: QemuVMShim) {
		super();
		this.vm = vm;

		this.timer.on('expired', async () => {
			// bye bye!
			this.logger.info(`[SocketVM] VM timer expired, resetting..`);
			await this.vm.Stop();
		});

		this.timer.on('expiry-near', async () => {
			this.logger.info(`[SocketVM] VM timer expires in 1 minute.`);
		});

		this.queue.on('turnQueue', (arr: Array<UserTimeTuple>) => {
			if (arr.length == 0) {
				this.BroadcastMessage((encoder: Shared.MessageEncoder) => {
					// Empty queue
					encoder.Init(8);
					encoder.SetTurnSrvMessage(0, []);
					return encoder.Finish();
				});
				return;
			}

			let front = this.queue.CurrentUser();

			for (let user of arr.filter((u) => u.user !== front)) {
				user.user.SendMessage((encoder: Shared.MessageEncoder) => {
					encoder.Init(16 + arr.length * (2 + kMaxUserNameLength));
					encoder.SetTurnSrvMessage(
						user.time,
						arr.map((item) => {
							return item.user.username;
						})
					);
					return encoder.Finish();
				});
			}

			if (front) {
				front.SendMessage((encoder: Shared.MessageEncoder) => {
					encoder.Init(16 + arr.length * (2 + kMaxUserNameLength));
					encoder.SetTurnSrvMessage(
						kTurnTimeSeconds * 1000,
						arr.map((item) => {
							return item.user.username;
						})
					);
					return encoder.Finish();
				});
			}
		});

		let self = this;

		this.vm.Events().on('statechange', async (state: VMState) => {
			if (state == VMState.Started) {
				self.logger.info('VM started');

				// start the display and add the events once
				if (self.vm.GetDisplay() == null) {
					self.vm.StartDisplay();

					self.display = self.vm.GetDisplay();

					self.logger.info('started display, adding events now');

					// add events
					self.display?.on('resize', (size: Size) => self.OnDisplayResized(size));
					self.display?.on('rect', (rect: Rect) => self.OnDisplayRectangle(rect));
				}

				await this.VMRunning();
			} else if (state == VMState.Stopped) {
				await this.VMStopped();
			}
		});
	}

	async Start() {
		await this.vm.Start();
	}

	async AddUser(user: VMUser) {
		user.username = VMUser.GenerateName();
		user.vm = this;

		this.logger.info({ user: user.username, ip: user.address }, 'User joined');

		await this.SendInitialScreen(user);

		// send an adduser to the user for themselves so they know their name
		await user.SendMessage((encoder: Shared.MessageEncoder) => {
			encoder.Init(4 + Shared.kMaxUserNameLength);
			encoder.SetAddUserMessage(user.username);
			return encoder.Finish();
		});

		// send an adduser for the other users
		for (let userEntry of this.users) {
			await user.SendMessage((encoder: Shared.MessageEncoder) => {
				encoder.Init(4 + Shared.kMaxUserNameLength);
				encoder.SetAddUserMessage(userEntry.username);
				return encoder.Finish();
			});

			// also let the other user know about this user joining
			await userEntry.SendMessage((encoder: Shared.MessageEncoder) => {
				encoder.Init(4 + Shared.kMaxUserNameLength);
				encoder.SetAddUserMessage(user.username);
				return encoder.Finish();
			});
		}

		// officially add the user
		this.users.push(user);
	}

	async RemUser(user: VMUser) {
		this.logger.info({ user: user.username, ip: user.address }, 'User left');

		this.users.splice(this.users.indexOf(user), 1);
		this.queue.TryRemove(user);

		// bye-bye!
		await this.BroadcastMessage((encoder: Shared.MessageEncoder) => {
			encoder.Init(4 + Shared.kMaxUserNameLength);
			encoder.SetRemUserMessage(user.username);
			return encoder.Finish();
		});
	}

	async OnWSMessage(user: VMUser, message: Buffer) {
		try {
			let messageBuffer = message.buffer.slice(message.byteOffset);
			this.OnMessage(user, await Shared.MessageDecoder.ReadMessage(messageBuffer, false));
		} catch (err) {
			// Log the error and close the connection
			this.logger.error({ err: err, user: user.username, ip: user.address }, `Error decoding message, closing connection`);
			user.connection.close();
			return;
		}
	}

	private async OnMessage(user: VMUser, message: Shared.DeserializedMessage) {
		switch (message.type) {
			case Shared.MessageType.Turn:
				this.queue.TryEnqueue(user);
				break;

			case Shared.MessageType.Mouse:
				if (user != this.queue.CurrentUser()) return;
				if (this.display == null) return;
				this.display.MouseEvent((message as Shared.MouseMessage).x, (message as Shared.MouseMessage).y, (message as Shared.MouseMessage).buttons);
				break;

			case Shared.MessageType.Key:
				if (user != this.queue.CurrentUser()) return;

				if (this.display == null) return;

				this.display.KeyboardEvent((message as Shared.KeyMessage).keysym, (message as Shared.KeyMessage).pressed);
				break;

			// ignore messages we don't know about
			default:
				break;
		}
	}

	private async BroadcastMessage(messageGenerator: (encoder: Shared.MessageEncoder) => ArrayBuffer) {
		await this.BroadcastBuffer(messageGenerator(new Shared.MessageEncoder()));
	}

	private async BroadcastBuffer(buffer: ArrayBuffer | Buffer) {
		for (let user of this.users) {
			await user.SendBuffer(buffer);
		}
	}

	private async VMRunning() {
		let self = this;

		this.display = this.vm.GetDisplay();
		this.timer.Start();
	}

	private async OnDisplayRectangle(rect: Rect) {
		let encoded = await this.MakeRectData(rect);
		await this.BroadcastMessage((encoder: Shared.MessageEncoder) => {
			encoder.Init(encoded.length + 8);
			encoder.SetDisplayRectMessage(rect.x, rect.y, encoded);
			return encoder.Finish();
		});
	}

	private async OnDisplayResized(size: Size) {
		let arr = await this.MakeFullScreen();

		for (let user of this.users) {
			for (let msg of arr) {
				await user.SendBuffer(msg);
			}
		}
	}

	private async MakeRectData(rect: Rect) {
		let display = this.vm.GetDisplay();

		// TODO: actually throw an error here
		if (display == null) return Buffer.from('no');

		let displaySize = display.Size();
		let encoded = await JPEGEncoder.Encode(display.Buffer(), displaySize, rect);

		return encoded;
	}

	private async MakeFullScreen() {
		let disp = this.display;
		if (disp == null) return [];
		let dispSize = disp.Size();

		let arr: Array<Buffer> = [];

		const addMessage = (enc: (encoder: Shared.MessageEncoder) => ArrayBuffer) => {
			arr.push(Buffer.from(enc(new Shared.MessageEncoder())));
		};

		let buffer = await this.MakeRectData({
			x: 0,
			y: 0,
			width: dispSize.width,
			height: dispSize.height
		});

		addMessage((encoder: Shared.MessageEncoder) => {
			encoder.Init(8);
			encoder.SetDisplaySizeMessage(dispSize.width, dispSize.height);
			return encoder.Finish();
		});

		addMessage((encoder: Shared.MessageEncoder) => {
			encoder.Init(buffer.length + 8);
			encoder.SetDisplayRectMessage(0, 0, buffer);
			return encoder.Finish();
		});
		return arr;
	}

	private async SendInitialScreen(user: VMUser) {
		let arr = await this.MakeFullScreen();
		for (let buffer of arr) await user.SendBuffer(buffer);
	}

	private async VMStopped() {
		// magic sleep. Makes it work.
		await sleep(50);
		await this.vm.Start();
	}
}
