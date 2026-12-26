import { markRaw } from "vue";
import { CollabVmSocket } from "../ts/api/collabvm_socket";
import { handleServerMessage } from "../ts/api/message_handlers";
import { AudioController } from "../ts/audio/audio_controller";
import { FrameRenderer } from "../ts/display/frame_renderer";
import { keyToKeysym } from "../ts/input/keysyms";
import { getVncMouseEvent, getVncMouseReleaseEvent } from "../ts/input/mouse";
import AppHeader from "./components/AppHeader.vue";
import VmCatalog from "./components/VmCatalog.vue";
import VmSession from "./components/VmSession.vue";

export default {
	components: {
		AppHeader,
		VmCatalog,
		VmSession,
	},
	data() {
		return {
			socket: null,
			frameRenderer: null,
			audioController: null,
			screenshotRefreshTimer: null,
			turnCountdownTimer: null,
			keyDownHandler: null,
			keyUpHandler: null,
			wsConnected: false,
			vms: [],
			domains: [],
			collapsedDomains: {},
			connectedVm: null,
			canvasReady: false,
			canvasWidth: 0,
			canvasHeight: 0,
			error: null,
			guestId: null,
			guestName: null,
			queue: [],
			users: [],
			currentTurnId: null,
			hasTurn: false,
			inQueue: false,
			queueState: null,
			turnTimeMs: 0,
			currentTurnTimeMs: 0,
			authEnabled: true,
			authOk: false,
			authUserId: null,
			authUsername: null,
			authError: null,
			authPermissions: [],
			audioEnabled: false,
			audioSupported: true,
			audioVolume: 100,
			audioError: null,
			screenshotTs: {},
			chatMessages: [],
			chatInput: "",
		};
	},
	methods: {
		connect() {
			this.socket = markRaw(
				new CollabVmSocket({
					onOpen: () => this.handleSocketOpen(),
					onClose: () => this.handleSocketClose(),
					onError: () => this.handleSocketError(),
					onMessage: (msg) => this.handleMessage(msg),
				}),
			);
			this.socket.connect();
		},

		handleSocketOpen() {
			this.wsConnected = true;
			this.error = null;
			this.send({ type: "list_vms" });
			if (this.authEnabled) {
				this.authenticate();
			}
		},

		handleSocketClose() {
			this.wsConnected = false;
		},

		handleSocketError() {
			this.error = "Failed to connect to server";
		},

		send(msg) {
			this.socket?.send(msg);
		},

		handleMessage(msg) {
			handleServerMessage(this, msg);
		},

		scrollChatToBottom() {
			this.$nextTick(() => {
				const chat = this.$refs.sessionView?.getChatMessages?.();
				if (!chat) return;
				chat.scrollTop = chat.scrollHeight;
			});
		},

		showError(error) {
			this.error = error;
			setTimeout(() => (this.error = null), 5000);
		},

		connectToVm(vmId) {
			this.send({ type: "connect_vm", vmId });
		},

		goHome() {
			if (this.connectedVm) {
				this.disconnectVm();
			}
		},

		disconnectVm() {
			if (this.connectedVm) {
				this.send({ type: "queue_leave", vmId: this.connectedVm });
			}
			this.send({ type: "stop_stream" });
			if (this.audioEnabled) {
				this.send({ type: "audio_enable", vmId: this.connectedVm, enabled: false });
				this.audioEnabled = false;
			}
			this.audioController?.disable();
			this.frameRenderer?.reset();
			this.connectedVm = null;
			this.canvasReady = false;
			this.queue = [];
			this.users = [];
			this.currentTurnId = null;
			this.hasTurn = false;
			this.inQueue = false;
			this.chatMessages = [];
			this.chatInput = "";
		},

		getVmName(vmId) {
			const vm = this.vms.find((v) => v.id === vmId);
			return vm ? vm.name : vmId;
		},

		statusClass(status) {
			switch (status) {
				case "running":
					return "bg-emerald-500/15 text-emerald-300 border border-emerald-500/30";
				case "starting":
					return "bg-amber-500/15 text-amber-300 border border-amber-500/30";
				case "error":
				case "stopped":
				default:
					return "bg-slate-500/15 text-slate-300 border border-slate-500/30";
			}
		},

		resizeCanvas(width, height) {
			this.frameRenderer?.resize(width, height);
		},

		drawFrame(msg) {
			if (!this.canvasReady) {
				this.resizeCanvas(msg.width + msg.x, msg.height + msg.y);
			}

			this.frameRenderer?.drawFrame(msg, (frame) => this.connectedVm === frame.vmId);
		},

		joinQueue() {
			if (!this.connectedVm) return;
			this.send({ type: "queue_join", vmId: this.connectedVm });
		},

		takeTurnFromDisplay() {
			if (!this.connectedVm || this.hasTurn || this.inQueue) return;
			this.joinQueue();
		},

		leaveQueue() {
			if (!this.connectedVm) return;
			this.send({ type: "queue_leave", vmId: this.connectedVm });
		},

		adminTurn(action) {
			if (!this.connectedVm) return;
			this.send({ type: "turn_admin", vmId: this.connectedVm, action });
		},

		sendChat() {
			const text = this.chatInput.trim();
			if (!text || !this.connectedVm) return;
			this.send({ type: "chat", vmId: this.connectedVm, message: text });
			this.chatInput = "";
		},

		handleChatKeydown(event) {
			if (event.key !== "Enter" || event.shiftKey) {
				return;
			}

			event.preventDefault();
			this.sendChat();
		},

		async toggleAudio() {
			if (!this.connectedVm || !this.audioController) return;

			if (!this.audioEnabled) {
				const ok = await this.audioController.enable(this.audioVolume);
				this.audioSupported = this.audioController.supported;
				this.audioError = this.audioController.error;
				if (!ok) return;

				this.send({ type: "audio_enable", vmId: this.connectedVm, enabled: true });
				this.audioEnabled = true;
				return;
			}

			this.send({ type: "audio_enable", vmId: this.connectedVm, enabled: false });
			this.audioEnabled = false;
			this.audioController.disable();
		},

		setAudioVolume() {
			this.audioController?.setVolume(this.audioVolume);
		},

		handleAudioFrame(msg) {
			if (!this.audioEnabled || !this.audioController) {
				return;
			}

			this.audioController.handleFrame(msg.data);
			this.audioError = this.audioController.error;
		},

		async authenticate() {
			this.authError = null;
			try {
				const token = await this.getAuthToken();
				if (!token) {
					this.authError = "No auth token available";
					return;
				}
				this.send({ type: "auth", token });
			} catch (err) {
				this.authError = err?.message || "Failed to authenticate";
			}
		},

		async getAuthToken() {
			const manual = prompt("Enter auth token");
			return manual || null;
		},

		handleMouse(event) {
			if (!this.hasTurn || !this.connectedVm || !this.canvasReady) {
				return;
			}

			const canvas = this.$refs.sessionView?.getCanvas?.();
			if (!canvas) return;

			const mouse = getVncMouseEvent(canvas, event);
			this.sendMouse(mouse);
			this.lastMouse = mouse;
			this.lastMouseSentAt = performance.now();
		},

		handleMouseLeave() {
			if (!this.hasTurn || !this.connectedVm) return;
			this.sendMouse(getVncMouseReleaseEvent());
		},

		sendMouse(mouse) {
			this.send({
				type: "mouse",
				vmId: this.connectedVm,
				x: mouse.x,
				y: mouse.y,
				buttons: mouse.buttons,
			});
		},

		handleKeyEvent(event, down) {
			if (!this.hasTurn || !this.connectedVm) return;
			if (this.isEditableEventTarget(event.target)) return;
			const keysym = keyToKeysym(event);
			if (!keysym) return;
			event.preventDefault();
			this.send({
				type: "key",
				vmId: this.connectedVm,
				keysym,
				down,
			});
		},

		isEditableEventTarget(target) {
			if (!(target instanceof HTMLElement)) {
				return false;
			}

			const tagName = target.tagName.toLowerCase();
			return tagName === "input" || tagName === "textarea" || tagName === "select" || target.isContentEditable;
		},

		userListClass(user) {
			if (user.id === this.currentTurnId) {
				return "bg-[#cfe2ff] text-neutral-950";
			}

			if (this.queue.some((queued) => queued.id === user.id)) {
				return "bg-[#ece1be] text-neutral-950";
			}

			return "text-neutral-200 hover:bg-white/[0.03]";
		},

		screenshotUrl(vmId) {
			const ts = this.screenshotTs[vmId] ?? Date.now();
			return `/api/v0/screenshot/${vmId}?t=${ts}`;
		},

		refreshScreenshots() {
			const now = Date.now();
			for (const vm of this.vms) {
				this.screenshotTs[vm.id] = now;
			}
		},

		updateTurnCountdown() {
			if (this.queueState !== "Active" || this.currentTurnTimeMs <= 0) {
				return;
			}

			this.currentTurnTimeMs = Math.max(0, this.currentTurnTimeMs - 1000);
		},

		async loadDomains() {
			try {
				const res = await fetch("/api/v0/domains");
				if (!res.ok) {
					throw new Error(`HTTP ${res.status}`);
				}
				this.domains = await res.json();
			} catch (err) {
				this.error = "failed to load domains";
			}
		},

		async loadVms() {
			try {
				const res = await fetch("/api/v0/vms");
				if (!res.ok) {
					throw new Error(`HTTP ${res.status}`);
				}
				this.vms = await res.json();
				this.refreshScreenshots();
			} catch (err) {
				this.error = "failed to load VMs";
			}
		},

		toggleDomain(domainId) {
			this.collapsedDomains = {
				...this.collapsedDomains,
				[domainId]: !this.collapsedDomains[domainId],
			};
		},

		isDomainCollapsed(domainId) {
			return this.collapsedDomains[domainId] === true;
		},

		setupFrameRenderer() {
			this.frameRenderer = markRaw(
				new FrameRenderer({
					getCanvas: () => this.$refs.sessionView?.getCanvas?.(),
					onResize: (width, height) => {
						this.canvasReady = true;
						this.canvasWidth = width;
						this.canvasHeight = height;
					},
				}),
			);
		},

		setupKeyboardHandlers() {
			this.keyDownHandler = (e) => this.handleKeyEvent(e, true);
			this.keyUpHandler = (e) => this.handleKeyEvent(e, false);
			window.addEventListener("keydown", this.keyDownHandler);
			window.addEventListener("keyup", this.keyUpHandler);
		},
	},
	computed: {
		queuePosition() {
			if (!this.guestId) return 0;
			const idx = this.queue.findIndex((q) => q.id === this.guestId);
			return idx === -1 ? 0 : idx + 1;
		},
		remainingTurnSeconds() {
			return Math.ceil(this.currentTurnTimeMs / 1000);
		},
		waitingTurnSeconds() {
			if (!this.inQueue || this.hasTurn || this.queuePosition <= 1) {
				return 0;
			}

			const turnsBeforeMine = Math.max(0, this.queuePosition - 2);
			return Math.ceil((this.currentTurnTimeMs + turnsBeforeMine * this.turnTimeMs) / 1000);
		},
		turnStatusText() {
			if (this.hasTurn) {
				if (this.queueState === "Active" && this.currentTurnTimeMs > 0) {
					return `Your turn expires in ${this.remainingTurnSeconds} seconds`;
				}
				return "You have the turn";
			}

			if (this.inQueue && this.queuePosition > 0) {
				return `Waiting for turn in ${this.waitingTurnSeconds} seconds, position ${this.queuePosition} in queue`;
			}

			return "";
		},
		currentTurnName() {
			if (!this.currentTurnId) return null;
			if (this.currentTurnId === this.guestId) return this.guestName || "You";
			const match = this.queue.find((q) => q.id === this.currentTurnId);
			return match ? match.name : this.currentTurnId;
		},
		displayName() {
			return this.authUsername || this.guestName || "...";
		},
		canManageTurns() {
			return this.authPermissions.includes("vm.manage_turns");
		},
		canChat() {
			return this.authPermissions.includes("vm.chat");
		},
		onlineUsers() {
			return this.users.length > 0
				? this.users
				: this.guestId
					? [{ id: this.guestId, name: this.displayName }]
					: [];
		},
		domainSections() {
			const sections = new Map();

			for (const domain of this.domains) {
				sections.set(domain.id, {
					id: domain.id,
					name: domain.name || domain.id,
					description: domain.description || "",
					owner: domain.owner || "",
					vms: [],
				});
			}

			for (const vm of this.vms) {
				const domainId = vm.domain || "main";
				if (!sections.has(domainId)) {
					sections.set(domainId, {
						id: domainId,
						name: domainId === "main" ? "CollabVM95" : domainId,
						description: "",
						owner: "",
						vms: [],
					});
				}

				sections.get(domainId).vms.push(vm);
			}

			return [...sections.values()]
				.filter((section) => section.vms.length > 0)
				.sort((a, b) => {
					if (a.id === "main") return -1;
					if (b.id === "main") return 1;
					return a.name.localeCompare(b.name);
				});
		},
	},
	async mounted() {
		this.audioController = markRaw(new AudioController());
		this.setupFrameRenderer();
		await Promise.all([this.loadDomains(), this.loadVms()]);

		this.screenshotRefreshTimer = setInterval(() => this.refreshScreenshots(), 5000);
		this.turnCountdownTimer = setInterval(() => this.updateTurnCountdown(), 1000);
		this.connect();
		this.setupKeyboardHandlers();
	},
	beforeUnmount() {
		this.socket?.close();
		this.audioController?.destroy();
		this.frameRenderer?.reset();

		if (this.screenshotRefreshTimer != null) {
			clearInterval(this.screenshotRefreshTimer);
		}
		if (this.turnCountdownTimer != null) {
			clearInterval(this.turnCountdownTimer);
		}
		if (this.keyDownHandler != null) {
			window.removeEventListener("keydown", this.keyDownHandler);
		}
		if (this.keyUpHandler != null) {
			window.removeEventListener("keyup", this.keyUpHandler);
		}
	},
};
