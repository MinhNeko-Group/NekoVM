# collabnet-software-updater

Simple python tool designed to keep the software on the CollabNet router homepage up to date.

Supports scraping from GitHub releases and Mozilla

## Setup

```bash
python -m venv venv
source venv/bin/activate
pip install --upgrade pip setuptools wheel
pip install -r requirements.txt
```

## Example software.json

```json
{
    "basedir": "./software",
    "software": [
        {
            "name": "7z",
            "type": "github",
            "source": {
                "org": "ip7z",
                "repo": "7zip"
            },
            "targets": [
                { "name": "win32_installer", "regex": "7z[0-9]{4}\\.exe$"},
                { "name": "win64_installer", "regex": "7z[0-9]{4}-x64\\.exe$"}
            ]
        },
        {
            "name": "firefox",
            "type": "mozilla",
            "targets": [
                { "name": "win32_esr", "channel": "firefox-esr-latest-ssl", "platform": "win", "lang": "en-US" },
                { "name": "win64_esr", "channel": "firefox-esr-latest-ssl", "platform": "win64", "lang": "en-US" }
            ]
        }
    ]
}
```