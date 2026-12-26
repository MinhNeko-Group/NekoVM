<template>
	<aside class="min-h-48 overflow-hidden rounded-xl bg-neutral-900/80 shadow-lg shadow-black/20 ring-1 ring-white/5">
		<div class="border-b border-neutral-700 bg-neutral-800/80 px-4 py-3 text-base font-semibold text-white">
			Users Online ({{ users.length }})
		</div>
		<ul class="max-h-72 divide-y divide-white/10 overflow-y-auto text-sm">
			<li v-for="user in users" :key="user.id" class="px-4 py-3 transition" :class="userListClass(user)">
				<span class="font-medium">{{ user.name }}</span>
			</li>
		</ul>
	</aside>
</template>

<script>
export default {
	props: {
		users: {
			type: Array,
			required: true,
		},
		userListClass: {
			type: Function,
			required: true,
		},
	},
};
</script>
