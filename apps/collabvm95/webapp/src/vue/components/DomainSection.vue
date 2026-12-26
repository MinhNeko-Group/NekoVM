<template>
	<section
		class="overflow-hidden rounded-xl border border-neutral-800 bg-neutral-900/45 shadow-sm shadow-black/30 ring-1 ring-white/5"
	>
		<div
			class="flex flex-col gap-3 border-b border-neutral-800 bg-neutral-900/80 px-4 py-3 sm:flex-row sm:items-center sm:justify-between"
		>
			<button
				class="min-w-0 text-left"
				type="button"
				:aria-expanded="!collapsed"
				@click="$emit('toggle', domain.id)"
			>
				<div class="flex min-w-0 items-center gap-2">
					<span class="text-sm text-neutral-500">{{ collapsed ? "▶" : "▼" }}</span>
					<h2 class="truncate text-xl font-semibold text-neutral-100">{{ domain.name }}</h2>
					<span
						class="rounded-full border border-neutral-700 bg-neutral-950/60 px-2 py-0.5 text-xs font-medium text-neutral-400"
						>{{ domain.vms.length }} VM{{ domain.vms.length === 1 ? "" : "s" }}</span
					>
				</div>
				<div
					v-if="domain.description"
					class="mt-1 truncate pl-6 text-sm leading-5 text-neutral-400 sm:max-w-2xl"
				>
					{{ domain.description }}
				</div>
			</button>
		</div>

		<div v-if="!collapsed" class="grid gap-6 px-4 py-4 sm:grid-cols-2 xl:grid-cols-3">
			<VmCard
				v-for="vm in domain.vms"
				:key="vm.id"
				:vm="vm"
				:screenshot-url="screenshotUrl"
				@connect="$emit('connect', $event)"
			/>
		</div>
	</section>
</template>

<script>
import VmCard from "./VmCard.vue";

export default {
	components: {
		VmCard,
	},
	props: {
		domain: {
			type: Object,
			required: true,
		},
		collapsed: {
			type: Boolean,
			default: false,
		},
		screenshotUrl: {
			type: Function,
			required: true,
		},
	},
	emits: ["connect", "toggle"],
};
</script>
