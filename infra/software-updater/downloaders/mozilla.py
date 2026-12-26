import aiohttp
import re
import urllib
from typing import Callable


class MozillaReleaseFetch:
    async def get_assets(self, targets: list):
        assets = []
        async with aiohttp.ClientSession() as session:
            for target in targets:
                # get download URL
                async with session.head(f"https://download.mozilla.org/", allow_redirects=False, params={
                    "product": target['channel'],
                    "os": target['platform'],
                    "lang": target['lang']
                }) as response:
                    # save Location header
                    dl_url = response.headers['location']

                # use regex to get version and filename
                match = re.search(
                    '\\/releases\\/(?P<version>.*?)\\/(?P<os>.*?)\\/(?P<lang>.*?)\\/(?P<filename>.*)$', dl_url)

                if match is None:
                    print(
                        f'Failed to scrape version for {target["channel"]} {target["os"]}')
                    continue

                version = urllib.parse.unquote(match.group('version'))
                filename = urllib.parse.unquote(match.group('filename'))

                # mozilla does not put architecture in their downloads because they have retap
                filename = filename.replace(
                    '.exe', f' {target["platform"]}.exe')

                print(f'{target["name"]}: Using {filename}')

                assets.append({
                    "target": target["name"],
                    "version": version,
                    "url": dl_url,
                    "filename": filename
                })
        return assets

    async def dl_asset(self, asset: dict, action: Callable) -> aiohttp.ClientResponse:
        async with aiohttp.ClientSession() as session:
            async with session.get(asset['url']) as response:
                await action(response)
