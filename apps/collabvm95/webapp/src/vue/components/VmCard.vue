<template>
	<div
		class="group cursor-pointer overflow-hidden rounded-lg border border-neutral-800 bg-neutral-900 text-neutral-100 shadow-sm shadow-black/30 ring-1 ring-white/5 transition hover:-translate-y-0.5 hover:border-neutral-500 hover:bg-neutral-900/95 hover:shadow-lg hover:shadow-black/40"
		@click="$emit('connect', vm.id)"
	>
		<div class="aspect-video w-full overflow-hidden bg-black">
			<img
				:src="screenshotUrl(vm.id)"
				:alt="vm.name"
				class="h-full w-full object-contain transition duration-200 group-hover:scale-[1.01]"
			/>
		</div>
		<div class="px-5 py-3.5 text-center">
			<div class="text-xl font-semibold leading-tight text-neutral-100">{{ vm.name }}</div>
			<div class="mt-0.5 text-sm text-neutral-500">Hosted by {{ vm.owner || "CollabVM" }}</div>
			<div
				class="mx-auto mt-2 max-w-80 overflow-hidden text-sm leading-5 text-neutral-400 [display:-webkit-box] [-webkit-box-orient:vertical] [-webkit-line-clamp:2]"
			>
				{{ vm.description || "Connect to this virtual machine and take a turn." }}
			</div>
		</div>
		<div
			class="flex items-center justify-center border-t border-neutral-800 bg-neutral-950/35 px-4 py-2.5 text-sm text-neutral-500"
		>
			<span class="flex items-center gap-1.5 text-neutral-400" title="Users online">👥 {{ vm.online ?? 0 }}</span>
		</div>
	</div>
</template>

<script>
export default {
	props: {
		vm: {
			type: Object,
			required: true,
		},
		screenshotUrl: {
			type: Function,
			required: true,
		},
	},
	emits: ["connect"],
};
</script>
