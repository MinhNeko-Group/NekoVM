import aiohttp
import re
from typing import Callable


class GithubReleaseFetch:
    def __init__(self, source: dict):
        self.__org = source['org']
        self.__repo = source['repo']
        self.__release_info = {}

    async def __get_release_info(self, release:str):
        async with aiohttp.ClientSession() as session:
            async with session.get(f"https://api.github.com/repos/{self.__org}/{self.__repo}/releases/{release}") as response:
                self.__release_info[release] = await response.json()

    async def get_assets(self, targets: list):
        assets = []
        for target in targets:
            # default to latest release
            target_release = target.get("release", "latest")
            # download release info if not present
            if self.__release_info.get(target_release) is None:
                await self.__get_release_info(target_release)
            release_info = self.__release_info[target_release]
            # filter assets
            matched_assets = list(filter(lambda asset: re.search(
                target['regex'], asset['name']) is not None, release_info['assets']))

            if len(matched_assets) == 0:
                print(f"No match for {target['name']}")
                continue
            elif len(matched_assets) > 1:
                print(
                    f"More than one result for {target['name']}, using first.")

            print(f"{target['name']}: Using {matched_assets[0]['name']}")

            assets.append({
                "target": target['name'],
                "version": release_info['tag_name'],
                "asset_id": matched_assets[0]['id'],
                "filename": matched_assets[0]['name'],
            })
        return assets

    async def dl_asset(self, asset: dict, action: Callable) -> aiohttp.ClientResponse:
        async with aiohttp.ClientSession(headers={'Accept': 'application/octet-stream'}) as session:
            async with session.get(f"https://api.github.com/repos/{self.__org}/{self.__repo}/releases/assets/{asset['asset_id']}") as response:
                await action(response)
