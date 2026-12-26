<template>
	<section
		class="flex max-h-80 min-h-72 min-w-0 max-w-full flex-col overflow-hidden rounded-lg border border-neutral-800 bg-neutral-900/60 shadow-lg shadow-black/20"
	>
		<div ref="chatMessages" class="min-w-0 flex-1 overflow-y-auto px-4 py-3 text-sm text-neutral-100">
			<div v-if="messages.length === 0" class="text-neutral-500">Welcome!</div>
			<div v-for="(m, i) in messages" :key="i" class="mb-2 flex min-w-0 gap-0.5">
				<span class="shrink-0 font-semibold text-neutral-400">{{ m.username }}</span>
				<span class="shrink-0 text-neutral-500">▸</span>
				<span class="chat-markdown min-w-0 flex-1 text-neutral-100" v-html="m.html"></span>
			</div>
		</div>
		<div class="flex border-t border-neutral-800 bg-neutral-950/60">
			<textarea
				:value="chatInput"
				class="max-h-32 min-h-10 min-w-0 flex-1 resize-none overflow-y-auto bg-transparent px-3 py-2 text-sm text-neutral-100 outline-none placeholder:text-neutral-500"
				placeholder="Type a message..."
				maxlength="500"
				rows="1"
				@input="$emit('chat-input-change', $event.target.value)"
				@keydown="$emit('chat-keydown', $event)"
			></textarea>
			<button
				class="bg-neutral-700 px-4 py-2 text-sm font-semibold text-white transition hover:bg-neutral-600"
				@click="$emit('send-chat')"
			>
				Send
			</button>
		</div>
	</section>
</template>

<script>
export default {
	props: {
		messages: {
			type: Array,
			required: true,
		},
		chatInput: {
			type: String,
			required: true,
		},
	},
	emits: ["chat-input-change", "chat-keydown", "send-chat"],
	methods: {
		getMessagesElement() {
			return this.$refs.chatMessages;
		},
	},
};
</script>
