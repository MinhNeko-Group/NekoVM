<template>
	<header class="border-b border-neutral-800 bg-neutral-950 text-neutral-300 shadow-sm">
		<nav class="flex h-11 items-stretch justify-between px-3">
			<div class="flex min-w-0 items-stretch">
				<button
					class="flex items-center gap-1.5 pr-4 text-sm font-semibold text-neutral-100 transition hover:text-white"
					@click="$emit('home')"
				>
					<span>CollabVM95</span>
				</button>
				<div class="flex items-stretch overflow-x-auto whitespace-nowrap text-sm">
					<a
						class="flex items-center border-b-3 border-neutral-300 px-4 text-white"
						href="#"
						@click.prevent="$emit('home')"
						>Home</a
					>
					<a
						class="flex items-center px-4 text-neutral-400 transition hover:bg-neutral-900 hover:text-white"
						href="#"
						>FAQ</a
					>
				</div>
			</div>
			<button
				class="flex items-center gap-1.5 pl-4 text-sm text-neutral-300 transition hover:text-white"
				type="button"
			>
				<span>👤</span>
				<span class="hidden max-w-40 truncate sm:inline">{{ displayName }}</span>
				<span class="text-xs">▾</span>
			</button>
		</nav>
	</header>
</template>

<script>
export default {
	props: {
		displayName: {
			type: String,
			required: true,
		},
	},
	emits: ["home"],
};
</script>
