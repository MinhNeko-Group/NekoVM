import { renderChatMarkdown } from "../chat/markdown";

export function handleServerMessage(app, msg) {
	switch (msg.type) {
		case "frame":
			if (app.connectedVm === msg.vmId) {
				app.drawFrame(msg);
			}
			break;

		case "resize":
			if (app.connectedVm === msg.vmId) {
				app.resizeCanvas(msg.width, msg.height);
			}
			break;

		case "vm_status":
			updateVmStatus(app, msg);
			break;

		case "vm_list":
			app.vms = msg.vms || [];
			app.refreshScreenshots();
			break;

		case "connected":
			app.connectedVm = msg.vmId;
			break;

		case "guest":
			app.guestId = msg.id;
			app.guestName = msg.name;
			break;

		case "queue_update":
			updateQueue(app, msg);
			break;

		case "turn":
			updateTurn(app, msg);
			break;

		case "auth":
			updateAuth(app, msg);
			break;

		case "audio":
			app.handleAudioFrame(msg);
			break;

		case "chat":
			addChatMessage(app, msg);
			break;

		case "error":
			app.showError(msg.error);
			break;
	}
}

function updateVmStatus(app, msg) {
	const vm = app.vms.find((v) => v.id === msg.vmId);
	if (vm) {
		vm.status = msg.status;
	}
}

function updateQueue(app, msg) {
	if (app.connectedVm !== msg.vmId) {
		return;
	}

	app.queue = msg.queue || [];
	app.users = msg.users || [];
	app.currentTurnId = msg.currentId || null;
	app.hasTurn = app.currentTurnId && app.guestId === app.currentTurnId;
	app.inQueue = app.hasTurn || app.queue.some((q) => q.id === app.guestId);
	app.queueState = msg.state || null;
	app.turnTimeMs = msg.turnTimeMs || 0;
	app.currentTurnTimeMs = msg.currentTurnTimeMs || 0;
}

function updateTurn(app, msg) {
	if (app.connectedVm !== msg.vmId) {
		return;
	}

	if (msg.userId === app.guestId) {
		app.hasTurn = msg.active;
	}
}

function updateAuth(app, msg) {
	if (msg.ok) {
		app.authOk = true;
		app.authUserId = msg.userId || null;
		app.authUsername = msg.username || null;
		app.authError = null;
		app.authPermissions = msg.permissions || [];
		return;
	}

	app.authOk = false;
	app.authUserId = null;
	app.authUsername = null;
	app.authError = msg.error || "auth failed";
	app.authPermissions = [];
}

function addChatMessage(app, msg) {
	if (app.connectedVm !== msg.vmId) {
		return;
	}

	app.chatMessages.push({
		userId: msg.userId,
		username: msg.username,
		message: msg.message,
		html: renderChatMarkdown(msg.message),
	});
	if (app.chatMessages.length > 200) {
		app.chatMessages.shift();
	}
	app.scrollChatToBottom();
}
