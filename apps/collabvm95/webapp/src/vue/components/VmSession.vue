<template>
	<section class="space-y-3">
		<div class="overflow-auto bg-transparent px-2 py-3">
			<div class="relative flex min-h-64 w-max min-w-full items-start justify-center">
				<canvas
					ref="vmCanvas"
					class="h-auto w-auto shrink-0"
					:class="{ 'cursor-pointer': !hasTurn && !inQueue }"
					:title="!hasTurn && !inQueue ? 'Click to take a turn' : undefined"
					@click="$emit('take-turn-from-display')"
					@mousedown="$emit('canvas-mouse', $event)"
					@mouseup="$emit('canvas-mouse', $event)"
					@mousemove="$emit('canvas-mouse', $event)"
					@mouseleave="$emit('canvas-mouse-leave')"
					@contextmenu.prevent
				></canvas>
				<div v-if="!canvasReady" class="absolute inset-0 flex items-center justify-center text-neutral-400">
					Waiting for frame...
				</div>
			</div>
		</div>

		<div class="flex flex-col items-center gap-2">
			<VmToolbar
				:turn-status-text="turnStatusText"
				:in-queue="inQueue"
				:audio-enabled="audioEnabled"
				:audio-supported="audioSupported"
				:audio-volume="audioVolume"
				:audio-error="audioError"
				:can-manage-turns="canManageTurns"
				@join-queue="$emit('join-queue')"
				@leave-queue="$emit('leave-queue')"
				@toggle-audio="$emit('toggle-audio')"
				@audio-volume-change="$emit('audio-volume-change', $event)"
				@admin-turn="$emit('admin-turn', $event)"
			/>
		</div>

		<div class="grid min-w-0 gap-3 lg:grid-cols-[minmax(240px,32vw)_minmax(0,1fr)]">
			<UsersPanel :users="onlineUsers" :user-list-class="userListClass" />
			<ChatPanel
				ref="chatPanel"
				:messages="chatMessages"
				:chat-input="chatInput"
				@chat-input-change="$emit('chat-input-change', $event)"
				@chat-keydown="$emit('chat-keydown', $event)"
				@send-chat="$emit('send-chat')"
			/>
		</div>
	</section>
</template>

<script>
import ChatPanel from "./ChatPanel.vue";
import UsersPanel from "./UsersPanel.vue";
import VmToolbar from "./VmToolbar.vue";

export default {
	components: {
		ChatPanel,
		UsersPanel,
		VmToolbar,
	},
	props: {
		canvasReady: {
			type: Boolean,
			required: true,
		},
		hasTurn: {
			type: Boolean,
			required: true,
		},
		inQueue: {
			type: Boolean,
			required: true,
		},
		turnStatusText: {
			type: String,
			default: "",
		},
		audioEnabled: {
			type: Boolean,
			required: true,
		},
		audioSupported: {
			type: Boolean,
			required: true,
		},
		audioVolume: {
			type: Number,
			required: true,
		},
		audioError: {
			type: String,
			default: null,
		},
		canManageTurns: {
			type: Boolean,
			required: true,
		},
		onlineUsers: {
			type: Array,
			required: true,
		},
		userListClass: {
			type: Function,
			required: true,
		},
		chatMessages: {
			type: Array,
			required: true,
		},
		chatInput: {
			type: String,
			required: true,
		},
	},
	emits: [
		"admin-turn",
		"audio-volume-change",
		"canvas-mouse",
		"canvas-mouse-leave",
		"chat-input-change",
		"chat-keydown",
		"join-queue",
		"leave-queue",
		"send-chat",
		"take-turn-from-display",
		"toggle-audio",
	],
	methods: {
		getCanvas() {
			return this.$refs.vmCanvas;
		},
		getChatMessages() {
			return this.$refs.chatPanel?.getMessagesElement();
		},
	},
};
</script>
