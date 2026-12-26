import { SocketComputerServer } from './SocketComputerServer.js';

(async () => {
	let backend = new SocketComputerServer();
	backend.Init();

	await backend.Listen();
})();
