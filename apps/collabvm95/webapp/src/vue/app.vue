<script src="./app.js"></script>

<template>
	<div class="min-h-screen bg-neutral-950 text-neutral-100">
		<AppHeader :display-name="displayName" @home="goHome" />

		<main class="w-full px-3 py-3">
			<div
				v-if="error"
				class="mb-6 rounded-lg border border-rose-500/40 bg-rose-500/10 px-4 py-3 text-sm text-rose-200"
			>
				{{ error }}
			</div>

			<div
				v-if="!wsConnected"
				class="rounded-xl border border-neutral-800 bg-neutral-900/40 px-6 py-16 text-center text-neutral-400"
			>
				Connecting to server...
			</div>

			<div
				v-else-if="!connectedVm && vms.length === 0"
				class="rounded-xl border border-neutral-800 bg-neutral-900/40 px-6 py-16 text-center text-neutral-400"
			>
				No virtual machines online
			</div>

			<VmCatalog
				v-else-if="!connectedVm"
				:domains="domainSections"
				:collapsed-domains="collapsedDomains"
				:screenshot-url="screenshotUrl"
				@connect="connectToVm"
				@toggle-domain="toggleDomain"
			/>

			<VmSession
				v-else
				ref="sessionView"
				:canvas-ready="canvasReady"
				:has-turn="hasTurn"
				:in-queue="inQueue"
				:turn-status-text="turnStatusText"
				:audio-enabled="audioEnabled"
				:audio-supported="audioSupported"
				:audio-volume="audioVolume"
				:audio-error="audioError"
				:can-manage-turns="canManageTurns"
				:online-users="onlineUsers"
				:user-list-class="userListClass"
				:chat-messages="chatMessages"
				:chat-input="chatInput"
				@take-turn-from-display="takeTurnFromDisplay"
				@canvas-mouse="handleMouse"
				@canvas-mouse-leave="handleMouseLeave"
				@join-queue="joinQueue"
				@leave-queue="leaveQueue"
				@toggle-audio="toggleAudio"
				@audio-volume-change="
					audioVolume = $event;
					setAudioVolume();
				"
				@admin-turn="adminTurn"
				@chat-input-change="chatInput = $event"
				@chat-keydown="handleChatKeydown"
				@send-chat="sendChat"
			/>
		</main>
	</div>
</template>
