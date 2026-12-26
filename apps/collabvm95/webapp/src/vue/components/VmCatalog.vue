<template>
	<div class="mx-auto w-full max-w-7xl space-y-5">
		<DomainSection
			v-for="domain in domains"
			:key="domain.id"
			:domain="domain"
			:collapsed="isCollapsed(domain.id)"
			:screenshot-url="screenshotUrl"
			@connect="$emit('connect', $event)"
			@toggle="$emit('toggle-domain', $event)"
		/>
	</div>
</template>

<script>
import DomainSection from "./DomainSection.vue";

export default {
	components: {
		DomainSection,
	},
	props: {
		domains: {
			type: Array,
			required: true,
		},
		collapsedDomains: {
			type: Object,
			required: true,
		},
		screenshotUrl: {
			type: Function,
			required: true,
		},
	},
	emits: ["connect", "toggle-domain"],
	methods: {
		isCollapsed(domainId) {
			return this.collapsedDomains[domainId] === true;
		},
	},
};
</script>
