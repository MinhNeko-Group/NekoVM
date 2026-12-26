# @computernewb/geolite-manager

Simple library that can automatically download and update the latest GeoLite2 database from MaxMind, and manage readers

## Usage

```ts
import { GeoLiteManager } from '@computernewb/geolite-manager';

// Create the manager
const geolite = new GeoLiteManager({
    // Directory where the GeoLite2 databases are stored
    directory: './geolite2',
    // Databases to manage. Normally, you want the two specified below
    databases: ['GeoLite2-ASN', 'GeoLite2-City'],
    // Automatically check for and download new database versions every x minutes. 0 to disable
    updateIntervalMinutes: 60,
    // https://www.maxmind.com/en/accounts/current/license-key
    maxmindAccountId: '',
    maxmindLicenseKey: ''
});

// Populate the versions table and download latest databases if needed
await geolite.init();

// Lookup an IP
let result = await geolite.getAll('1.1.1.1'); // https://github.com/runk/mmdb-lib/blob/master/src/reader/response.ts
```