export class CollabVmSocket {
	constructor({ onOpen, onClose, onError, onMessage, reconnectDelayMs = 3000 } = {}) {
		this.onOpen = onOpen;
		this.onClose = onClose;
		this.onError = onError;
		this.onMessage = onMessage;
		this.reconnectDelayMs = reconnectDelayMs;
		this.ws = null;
		this.reconnectTimer = null;
		this.shouldReconnect = true;
	}

	connect() {
		this.shouldReconnect = true;
		this.clearReconnectTimer();

		const wsUrl = `${location.protocol === "https:" ? "wss" : "ws"}://${location.host}/api/v0/ws`;
		this.ws = new WebSocket(wsUrl);

		this.ws.onopen = () => {
			this.onOpen?.();
		};

		this.ws.onclose = () => {
			this.onClose?.();
			this.scheduleReconnect();
		};

		this.ws.onerror = () => {
			this.onError?.();
		};

		this.ws.onmessage = (event) => {
			this.onMessage?.(JSON.parse(event.data));
		};
	}

	send(message) {
		if (this.ws?.readyState === WebSocket.OPEN) {
			this.ws.send(JSON.stringify(message));
		}
	}

	close() {
		this.shouldReconnect = false;
		this.clearReconnectTimer();
		this.ws?.close();
		this.ws = null;
	}

	scheduleReconnect() {
		if (!this.shouldReconnect || this.reconnectTimer != null) {
			return;
		}

		this.reconnectTimer = setTimeout(() => {
			this.reconnectTimer = null;
			this.connect();
		}, this.reconnectDelayMs);
	}

	clearReconnectTimer() {
		if (this.reconnectTimer == null) {
			return;
		}

		clearTimeout(this.reconnectTimer);
		this.reconnectTimer = null;
	}
}
