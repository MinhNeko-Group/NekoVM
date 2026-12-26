import { QemuVmDefinition, QemuVM } from '@computernewb/superqemu';
import { Slot_PCDef } from './SlotQemuDefs.js';

import { FastifyInstance, fastify, FastifyRequest } from 'fastify';
import * as fastifyWebsocket from '@fastify/websocket';

import { SocketVM } from './SocketVM.js';
import { VMUser } from './VMUser.js';
import pino from 'pino';
import { QemuVMShim } from './qemu/qemu_vm.js';

// CONFIG types (not used yet)
export type SocketComputerConfig_VM = {
	ramsize: string;
	hda: string;
	netdev: string;
};

export type SocketComputerConfig = {
	listen: string;
	port: number;
	vm: SocketComputerConfig_VM;
};

export class SocketComputerServer {
	private vm: SocketVM | null = null;
	private fastify: FastifyInstance = fastify({
		exposeHeadRoutes: false
	});

	private logger = pino({
		name: "Sc2Server"
	});

	Init() {
		this.fastify.register(fastifyWebsocket.default);
		this.fastify.register(async (app, _) => this.Routes(app), {});
	}

	async Listen() {
		try {
			this.logger.info('Backend starting...');

			// create and start teh VMxorz!!!!
			await this.InitVM();

			await this.fastify.listen({
				host: '127.0.0.1',
				port: 4050
			});
		} catch (err) {
			this.logger.error(err, 'Error listening');
			return;
		}
	}

	async InitVM() {
		// Create the VM definition
		let diskpath = '/srv/collabvm/vms/socket1/winxp.qcow2';
		let slotDef: QemuVmDefinition = Slot_PCDef('2G', '-netdev vde,id=vm.wan,sock=/srv/collabvm/socket_vde2_switch.ctl', 'rtl8139', 'c0:11:ab:69:44:02', true, diskpath, 'qcow2');

		// Create the VM
		this.vm = new SocketVM(new QemuVMShim(slotDef, {
			cpuUsageMax: 50,
			runOnCpus: [ 2 ],
			periodMs: 10
		}));

		// Boot it up
		await this.vm.Start();
	}

	Routes(app: FastifyInstance) {
		let self = this;

		// @ts-ignore (fastify types are broken...)
		app.get('/', { websocket: true }, (connection: fastifyWebsocket.WebSocket, req: FastifyRequest) => {
			let address = req.ip;
			if (req.headers['cf-connecting-ip'] !== undefined) {
				address = req.headers['cf-connecting-ip'] as string;
			}

			if(self.vm == null) {
				connection.close(1000, "VM is not running");
				return;
			}


			self.vm?.AddUser(new VMUser(connection, address));
		});
	}
}
