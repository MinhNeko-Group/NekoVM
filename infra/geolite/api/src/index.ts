import fastify from 'fastify';
import { readFile } from 'fs/promises';
import type { ConfigFormat } from './config.js';
import pino from 'pino';
import * as toml from 'toml';
import { GeoLiteManager } from '@computernewb/geolite-manager';
import { Address4, Address6 } from 'ip-address';

const logger = pino();

let config: ConfigFormat;
let configPath = process.argv[2] || './config.toml';

try {
	let configRaw = await readFile(configPath, { encoding: 'utf-8' });
	config = toml.parse(configRaw);
} catch (e) {
	logger.error('Fatal error reading config file: %s', (e as Error).message);
	process.exit(1);
}

if (config.geolite.databases.indexOf('GeoLite2-City') !== -1 && config.geolite.databases.indexOf('GeoLite2-Country') !== -1) {
	logger.warn('GeoLite2-Country is redundant when GeoLite2-City is in use. Ignoring the former.');
	config.geolite.databases.splice(config.geolite.databases.indexOf('GeoLite2-Country'));
}

const geolite = new GeoLiteManager(config.geolite, logger.child({ module: 'geolite' }));
await geolite.init();

const app = fastify({ loggerInstance: logger.child({ module: 'http' }) });

app.get('/ip/:ipAddr', async (request, reply) => {
	const { ipAddr } = request.params as { ipAddr: string };

	if (!Address4.isValid(ipAddr) && !Address6.isValid(ipAddr)) {
		reply.code(400);
		return { error: 'invalid ip address' };
	}

	return await geolite.getAll(ipAddr);
});

app.listen({ host: config.http.host, port: config.http.port });
