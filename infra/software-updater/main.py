import asyncio
import aiohttp
import sys
import json
import os
import time
from downloaders.github import GithubReleaseFetch
from downloaders.mozilla import MozillaReleaseFetch


async def save_chunked(response: aiohttp.ClientResponse, filename: str, path: str):
    print(f"{filename}: {response.content_length} bytes")
    with open(path, 'wb') as file:
        async for chunk in response.content.iter_chunked(8389408):
            file.write(chunk)


async def main():
    config_file_path = sys.argv[1] if len(sys.argv) >= 2 else './software.json'
    # load config
    with open(config_file_path, 'r', encoding='utf8') as file:
        config = json.load(file)
    # ensure basedir
    if not os.path.isdir(config['basedir']):
        os.mkdir(config['basedir'])
    # load current.json if exists, otherwise create blank
    current_json_path = os.path.join(config['basedir'], 'current.json')
    if os.path.isfile(current_json_path):
        with open(current_json_path, 'r', encoding='utf8') as file:
            current = json.load(file)
    else:
        current = {}
    # loop over each program
    for program in config['software']:
        print(f'Downloading {program["name"]}')
        # ensure program directory
        prog_dir = os.path.join(config['basedir'], program['name'])
        if not os.path.isdir(prog_dir):
            os.mkdir(prog_dir)
        # add to current if not present
        if current.get(program['name']) is None:
            current[program['name']] = {}
        # init downloader
        match program['type']:
            case 'github':
                fetch = GithubReleaseFetch(program['source'])
            case 'mozilla':
                fetch = MozillaReleaseFetch()
            case _:
                raise ValueError(program['type'])
        # fetch assets
        assets = await fetch.get_assets(program['targets'])
        # loop over assets
        for asset in assets:
            # ensure version directory
            ver_dir = os.path.join(prog_dir, asset['version'])
            if not os.path.isdir(ver_dir):
                os.mkdir(ver_dir)
            # get path
            asset_path = os.path.join(ver_dir, asset['filename'])
            # add to current if not present
            if current[program['name']].get(asset['target']) is None:
                current[program['name']][asset['target']] = {}
            # up to date
            elif current[program['name']][asset['target']]['version'] == asset['version'] and os.path.isfile(current[program['name']][asset['target']]['path']):
                print(
                    f'{program["name"]}: {asset["target"]} already downloaded, skipping')
                continue
            # update version in current
            current[program['name']][asset['target']
                                     ]['version'] = asset['version']
            current[program['name']][asset['target']
                                     ]['path'] = os.path.realpath(asset_path)
            # download
            print(f'{program["name"]}: Downloading {asset["filename"]}')
            await fetch.dl_asset(asset, lambda response: save_chunked(response, asset['filename'], asset_path))

            print(f'Finished downloading {asset["filename"]}')
    # save current
    current['updated'] = round(time.time())
    with open(current_json_path, "w", encoding="utf8") as file:
        json.dump(current, file)

if __name__ == '__main__':
    asyncio.run(main())
