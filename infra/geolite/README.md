# geolite

This repository contains two TypeScript packages:

- `manager/`: Library that handles automatically downloading and updating MaxMind's GeoLite2 databases, and makes readers available
- `api/`: Small service that uses the above library to make GeoLite2 data available to various system services via a minimal REST API