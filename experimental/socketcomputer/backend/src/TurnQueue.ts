import { EventEmitter } from 'node:events';
import Queue from 'mnemonist/queue.js';
import { VMUser } from './VMUser';

export const kTurnTimeSeconds = 18;

export type UserTimeTuple = {
	user: VMUser;
	// waiting time if this user is not the front.
	time: number;
};

// the turn queue. yes this is mostly stolen from cvmts but I make it cleaner by Seperate!!!!!!!
export class TurnQueue extends EventEmitter {
	private queue: Queue<VMUser> = new Queue<VMUser>();
	private turnTime = kTurnTimeSeconds;
	private interval: NodeJS.Timeout | null = null;

	constructor() {
		super();
	}

	public CurrentUser(): VMUser | null {
		if (this.queue.peek() == undefined) return null;
		// We already check if it'll be undefined
		return this.queue.peek()!;
	}

	public TryEnqueue(user: VMUser) {
		// Already the current user
		if (this.CurrentUser() == user) return;

		// Already in the queue
		if (this.queue.toArray().indexOf(user) !== -1) return;

		this.queue.enqueue(user);
		if (this.queue.size == 1) this.nextTurn();
		else this.updateQueue();
	}

	public TryRemove(user: VMUser) {
		if (this.queue.toArray().indexOf(user) !== -1) {
			let hadTurn = this.CurrentUser() === user;
			this.queue = Queue.from(this.queue.toArray().filter((u) => u !== user));
			if (hadTurn) this.nextTurn();
		}
	}

	private turnInterval() {
		this.turnTime--;
		if (this.turnTime < 1) {
			this.queue.dequeue();
			this.nextTurn();
		}
	}

	private updateQueue() {
		// removes the front of the quuee
		let arr = this.queue.toArray();

		let arr2: Array<UserTimeTuple> = arr.map((u, index) => {
			let time = this.turnTime * 1000;
			if (index != 0) {
				time = this.turnTime * 1000 + (index - 1) * (kTurnTimeSeconds * 1000);
			}
			return {
				user: u,
				time: time
			};
		}, this);

		this.emit('turnQueue', arr2);
	}

	private nextTurn() {
		clearInterval(this.interval!);
		if (this.queue.size === 0) {
		} else {
			this.turnTime = kTurnTimeSeconds;
			this.interval = setInterval(() => this.turnInterval(), 1000);
		}

		this.updateQueue();
	}
}
