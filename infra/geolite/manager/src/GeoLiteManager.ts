import * as maxmind from 'maxmind';
import * as fs from 'fs/promises';
import * as path from 'node:path';
import { Readable } from 'node:stream';
import { ReadableStream } from 'node:stream/web';
import { finished } from 'node:stream/promises';
import { execa } from 'execa';
import pino from 'pino';

export type GeoLite2ASN = 'GeoLite2-ASN';
export type GeoLite2City = 'GeoLite2-City';
export type GeoLite2Country = 'GeoLite2-Country';

export type GeoLite2DatabaseName = GeoLite2ASN | GeoLite2City | GeoLite2Country;

export type GeoLiteManagerConfig = {
	directory: string;
	databases: Array<GeoLite2DatabaseName>;
	updateIntervalMinutes: number;
	maxmindAccountId: string;
	maxmindLicenseKey: string;
};

export type GeoLiteVersionTable = {
	databases: {
		[db in GeoLite2DatabaseName]?: {
			version: string;
			lastUpdate: string;
		};
	};
};

export class GeoLiteManager {
	private directory: string;
	private databases: Array<GeoLite2DatabaseName>;
	private versions: GeoLiteVersionTable | null = null;
	private versionsFile: string;
	private readers: Map<GeoLite2DatabaseName, maxmind.Reader<maxmind.Response>>;
	private updateIntervalMinutes: number;
	private updateInterval: NodeJS.Timeout | null;
	private accountID: string;
	private licenseKey: string;
	private logger: pino.Logger;

	constructor(config: GeoLiteManagerConfig, logger?: pino.Logger) {
		this.logger = logger || pino();
		if (!config.directory.endsWith('/')) {
			config.directory += '/';
		}
		this.directory = path.resolve(config.directory);
		this.databases = config.databases;
		this.versionsFile = path.join(this.directory, 'geolite.json');
		this.readers = new Map();
		this.updateIntervalMinutes = config.updateIntervalMinutes;
		this.updateInterval = null;
		this.accountID = config.maxmindAccountId;
		this.licenseKey = config.maxmindLicenseKey;
	}

	async init() {
		this.logger.info({ event: 'init' });
		await this.ensureDirectoryExists();
		// Read or create versions table
		try {
			let verRaw = await fs.readFile(this.versionsFile, { encoding: 'utf-8' });

			this.versions = JSON.parse(verRaw);
		} catch (e) {
			if ((e as NodeJS.ErrnoException).code !== 'ENOENT') {
				throw e;
			}
		}

		if (!this.versions) {
			this.versions = { databases: {} };
		}

		if (!this.versions.databases) {
			this.versions.databases = {};
		}

		await this.updateAllDatabases();

		if (this.updateIntervalMinutes === 0 || typeof this.updateIntervalMinutes !== 'number') {
			this.logger.info({ autoUpdates: 'disabled' });
		} else {
			if (this.updateInterval) {
				clearInterval(this.updateInterval);
			}
			this.updateInterval = setInterval(() => this.updateAllDatabases(), this.updateIntervalMinutes * 1000 * 60);
			this.logger.info({ autoUpdates: 'enabled', minuteInterval: this.updateIntervalMinutes });
		}
	}

	async updateDatabase(database: GeoLite2DatabaseName, noSaveVersionTable: boolean = false) {
		if (!this.versions?.databases) {
			throw new Error('must init updater before calling updateDatabase');
		}
		this.logger.info({ database, event: 'update/check' });
		let latestVer = await this.getLatestVersion(database);

		if (!this.versions.databases[database]?.version || this.versions.databases[database].version !== latestVer) {
			await this.downloadDatabase(database, latestVer);
			this.logger.info({ database, event: 'update/success', version: latestVer });

			if (this.readers.has(database)) {
				this.readers.delete(database);
			}

			this.versions.databases[database] = {
				version: latestVer,
				lastUpdate: new Date().toISOString()
			};

			if (!noSaveVersionTable) {
				await this.saveVersionTable();
			}
		} else {
			this.logger.info({ database, event: 'update/upToDate', version: this.versions.databases[database].version });
		}
	}

	async updateAllDatabases() {
		if (!this.versions?.databases) {
			throw new Error('must init updater before calling updateAllDatabases');
		}
		this.logger.info({ event: 'updateAll/start' });
		for (let db of this.databases) {
			try {
				await this.updateDatabase(db, true);
			} catch (error) {
				this.logger.error({ database: db, event: 'update/failed', error });
				if (!this.versions.databases[db]?.version) {
					throw new Error(`update ${db} failed and no cached version available.`);
				}
			}
		}
		await this.saveVersionTable();
		this.logger.info({ event: 'updateAll/success' });
	}

	private genAuthHeader(): string {
		return `Basic ${Buffer.from(`${this.accountID}:${this.licenseKey}`).toString('base64')}`;
	}

	private async ensureDirectoryExists(): Promise<void> {
		let stat;
		try {
			stat = await fs.stat(this.directory);
		} catch (e) {
			var error = e as NodeJS.ErrnoException;
			if (error.code === 'ENOTDIR') {
				this.logger.warn('File exists at GeoLite directory path, unlinking...');
				await fs.unlink(this.directory.substring(0, this.directory.length - 1));
			} else if (error.code !== 'ENOENT') {
				this.logger.error('Failed to access GeoLite directory: %s', error.message);
				process.exit(1);
			}
			this.logger.info('Creating GeoLite directory: %s', this.directory);
			await fs.mkdir(this.directory, { recursive: true });
			return;
		}
	}

	async getGeoLiteReader<T extends maxmind.Response>(database: GeoLite2DatabaseName): Promise<maxmind.Reader<T>> {
		if (!this.versions?.databases) {
			throw new Error('must init updater before calling getGeoLiteReader');
		}

		if (!this.versions.databases[database]) {
			throw new Error(`database ${database} not in version table (did init() complete?)`);
		}

		if (this.readers.has(database)) {
			this.logger.debug({ database, event: 'reader/useExisting' });
			return this.readers.get(database) as maxmind.Reader<T>;
		} else {
			let dbpath = path.join(this.directory, this.versions.databases[database].version, `${database}.mmdb`);
			this.logger.info({ database, event: 'reader/load', path: dbpath });
			let reader = await maxmind.open<T>(dbpath);
			this.readers.set(database, reader);
			return reader;
		}
	}

	async getGeoLiteAsnReader() {
		return await this.getGeoLiteReader<maxmind.AsnResponse>('GeoLite2-ASN');
	}

	async getGeoLiteCityReader() {
		return await this.getGeoLiteReader<maxmind.CityResponse>('GeoLite2-City');
	}

	async getGeoLiteCountryReader() {
		return await this.getGeoLiteReader<maxmind.CountryResponse>('GeoLite2-Country');
	}

	async getLatestVersion(database: GeoLite2DatabaseName): Promise<string> {
		let res = await fetch(this.getDatabaseUrl(database), {
			redirect: 'follow',
			method: 'HEAD',
			headers: {
				Authorization: this.genAuthHeader()
			}
		});
		let disposition = res.headers.get('Content-Disposition');
		if (!disposition) {
			throw new Error(`Failed to get latest version of ${database} database: No Content-Disposition header`);
		}
		let filename = disposition.match(/filename=(.*)$/);
		if (!filename?.[1]) {
			throw new Error(`Failed to get latest version of ${database} database: Could not parse version from Content-Disposition header`);
		}
		return filename[1].replace(/\.tar\.gz$/, '');
	}

	async downloadDatabase(database: GeoLite2DatabaseName, version: string): Promise<void> {
		let tarballPath = path.join(this.directory, version + '.tar.gz');
		let file = await fs.open(tarballPath, fs.constants.O_CREAT | fs.constants.O_TRUNC | fs.constants.O_WRONLY);
		let stream = file.createWriteStream();
		this.logger.info({ database, event: 'update/download/start', version, tarballPath });
		let res = await fetch(this.getDatabaseUrl(database), {
			redirect: 'follow',
			headers: {
				Authorization: this.genAuthHeader()
			}
		});
		await finished(Readable.fromWeb(res.body as ReadableStream<any>).pipe(stream));
		this.logger.info({ database, event: 'update/download/finish', version });
		this.logger.info({ database, event: 'update/download/extractTarball', version });
		// yeah whatever
		let tar = await execa('tar', ['xzf', tarballPath], { cwd: this.directory });
		if (tar.exitCode !== 0) {
			throw new Error(`failed to unpack ${database} tarball: tar exited with code ${tar.exitCode}`);
		}
		this.logger.info({ database, event: 'update/download/unlinkTarball', version });
		await fs.unlink(tarballPath);
	}

	private getDatabaseUrl(database: GeoLite2DatabaseName) {
		return `https://download.maxmind.com/geoip/databases/${database}/download?suffix=tar.gz`;
	}

	private async saveVersionTable() {
		await fs.writeFile(this.versionsFile, JSON.stringify(this.versions), { encoding: 'utf-8' });
	}

	async getAsn(ip: string) {
		let reader = await this.getGeoLiteAsnReader();
		return reader.get(ip);
	}

	async getCity(ip: string) {
		let reader = await this.getGeoLiteCityReader();
		return reader.get(ip);
	}

	async getCountry(ip: string) {
		let reader = await this.getGeoLiteCountryReader();
		return reader.get(ip);
	}

	async getAll(ip: string): Promise<maxmind.AsnResponse & maxmind.CityResponse & maxmind.CountryResponse> {
		let result = {};

		if (this.databases.indexOf('GeoLite2-ASN') !== -1) {
			Object.assign(result, await this.getAsn(ip));
		}

		if (this.databases.indexOf('GeoLite2-City') !== -1) {
			Object.assign(result, await this.getCity(ip));
		} else if (this.databases.indexOf('GeoLite2-Country') !== -1) {
			// City includes everything Country has, so only use Country if City is not loaded
			Object.assign(result, await this.getCountry(ip));
		}

		return result as maxmind.AsnResponse & maxmind.CityResponse & maxmind.CountryResponse;
	}
}
