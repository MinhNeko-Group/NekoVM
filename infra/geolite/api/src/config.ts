import type { GeoLiteManager, GeoLiteManagerConfig } from '@computernewb/geolite-manager';

export type HTTPConfig = {
	host: string;
	port: number;
};

export type ConfigFormat = {
	http: HTTPConfig;
	geolite: GeoLiteManagerConfig;
};
