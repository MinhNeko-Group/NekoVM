import { defineConfig } from "vite";
import vue from "@vitejs/plugin-vue";
import vueDevTools from "vite-plugin-vue-devtools";
import tailwindcss from "@tailwindcss/vite";

// https://vite.dev/config/
export default defineConfig({
	base: "",
	root: "src",
	build: {
		outDir: "../dist",
	},
	plugins: [tailwindcss(), vue(), vueDevTools()],
	server: {
		proxy: {
			"/api/v0/ws": {
				target: "ws://127.0.0.1:57777",
				ws: true,
				changeOrigin: true,
				rewriteWsOrigin: true,
			},
			"/api": {
				target: "http://127.0.0.1:57777",
				changeOrigin: true,
			},
		},
	},
});
