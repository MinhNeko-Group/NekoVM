<template>
	<div class="flex flex-col items-center gap-2">
		<div v-if="turnStatusText" class="text-sm font-semibold text-neutral-100">{{ turnStatusText }}</div>

		<div class="flex flex-wrap justify-center gap-2">
			<button v-if="!inQueue" class="vm-button" @click="$emit('join-queue')">Take Turn</button>
			<button v-else class="vm-button" @click="$emit('leave-queue')">Leave Queue</button>
			<button
				class="vm-button"
				type="button"
				:class="{ 'bg-emerald-700 hover:bg-emerald-600': audioEnabled }"
				:disabled="!audioSupported"
				@click="$emit('toggle-audio')"
			>
				{{ audioEnabled ? "Audio On" : "Audio Off" }}
			</button>
			<button class="vm-button" type="button">Keyboard</button>
			<button class="vm-button" type="button">Vote For Reset</button>
			<button class="vm-button" type="button">Screenshot</button>
			<button class="vm-button" type="button">Ctrl+Alt+Del</button>
		</div>

		<div v-if="audioEnabled" class="flex items-center gap-2 text-xs text-neutral-400">
			<span>Volume</span>
			<input
				:value="audioVolume"
				class="h-1.5 w-32 accent-neutral-300"
				type="range"
				min="0"
				max="100"
				@input="$emit('audio-volume-change', Number($event.target.value))"
			/>
			<span class="w-8 text-right">{{ audioVolume }}%</span>
		</div>
		<div v-if="audioError" class="text-xs text-rose-300">{{ audioError }}</div>

		<div v-if="canManageTurns" class="flex flex-wrap justify-center gap-2">
			<button class="vm-button" type="button">Restore</button>
			<button class="vm-button" type="button">Reboot</button>
			<button class="vm-button" @click="$emit('admin-turn', 'clear')">Clear Turn Queue</button>
			<button class="vm-button" @click="$emit('admin-turn', 'bypass')">Bypass Turn</button>
			<button class="vm-button" @click="$emit('admin-turn', 'end_turn')">End Turn</button>
			<button class="vm-button" @click="$emit('admin-turn', 'indefinite')">Indefinite Turn</button>
			<button class="vm-button" type="button">Ghost Turn (Off)</button>
			<button class="vm-button" type="button">QEMU Monitor</button>
		</div>
	</div>
</template>

<script>
export default {
	props: {
		turnStatusText: {
			type: String,
			default: "",
		},
		inQueue: {
			type: Boolean,
			required: true,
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
	},
	emits: ["admin-turn", "audio-volume-change", "join-queue", "leave-queue", "toggle-audio"],
};
</script>
