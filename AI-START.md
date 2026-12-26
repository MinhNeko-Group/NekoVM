# For AI assistants: how to run NekoVM

You are being given this repository (NekoVM, a collection of ComputerNewb's
public CollabVM sources) and asked to get it running. Read this file first,
then `README.md` and `UPSTREAM.md`. Everything needed is in the repo —
`config.example.*` files document every setting inline.

## The short version

```sh
./start.sh            # installs/builds if needed, then runs server + webapp
./start.sh --install  # only install/build
./start.sh --server   # only the backend
./start.sh --webapp   # only the frontend dev server
```

`start.sh` copies `config.example.toml` → `config.toml` and
`config.example.json` → `config.json` on first run and never overwrites them.

## What runs what

| Piece | Path | Stack | Default endpoint |
| --- | --- | --- | --- |
| Backend server | `apps/server-ts` | TypeScript/Node workspaces (`cvmts` + Rust module `cvm-rs`) | `http://0.0.0.0:6004` (`[http]` in `config.toml`) |
| Web frontend | `apps/webapp` | TypeScript, built/served with Parcel | dev server `http://127.0.0.1:8080` (`WEBAPP_PORT` env) |

Only `apps/server-ts` + `apps/webapp` are the live stack. Everything else is
reference material: `legacy/` (original C++ 1.2.11 server and friends),
`experimental/` (Rust/C# rewrites), `libs/`, `packages/`, `infra/`, `docs/`,
`apps/auth-*`, `apps/collabvm95`, `apps/webapp-agents`.

## Prerequisites

- Node.js LTS + yarn (server pins `yarn@4.1.1` via `packageManager`/corepack;
  webapp pins yarn 1.22.22 — just run `corepack enable` and use `yarn`)
- Rust toolchain (`rustup`) — the server builds a native module (`cvm-rs`)
- NASM
- QEMU (`qemu-system-x86_64`) — only if the VM is QEMU-backed; a `vncvm`
  config needs no QEMU

Install on Debian/Ubuntu:

```sh
sudo apt-get install -y git nasm build-essential cmake curl qemu-system-x86
curl -fsSL https://deb.nodesource.com/setup_22.x | sudo bash - && sudo apt-get install -y nodejs
curl --proto '=https' --tlsv1.2 -sSf https://sh.rustup.rs | sh
corepack enable
```

## Steps (what start.sh does, step by step)

1. Clone with submodules (binary-protocol is pinned per-app):
   `git clone --recurse-submodules https://github.com/MinhNeko-Group/NekoVM.git`
2. Server: `cd apps/server-ts && cp config.example.toml config.toml && yarn && yarn build && yarn serve`
3. Webapp: `cd apps/webapp && cp config.example.json config.json && yarn && yarn build`
   (production: serve `dist/` from any static web server;
   development: `yarn serve`)

## Config essentials

- Server `apps/server-ts/config.toml` is fully commented. Minimum to touch:
  `[collabvm] node`, `displayname`, `motd`, and change `adminpass`/`modpass`
  (they are SHA256 hashes — generate with `printf "<password>" | sha256sum -`).
  `[http] port` defaults to `6004`. The `[vm]` section points at your VM
  image/QEMU or at a VNC endpoint (`vm.type = "vncvm"`).
- Webapp `apps/webapp/config.json`: set `ServerAddresses` to your server,
  e.g. `"ws://127.0.0.1:6004"` for local testing (the example file points at
  computernewb.com's public instances — replace them).
- `start.sh` runs the webapp dev server on `127.0.0.1:8080`
  (override with `WEBAPP_PORT=9000 ./start.sh`).

## Safety notes

- This software lets strangers control a VM. Run it as a deprivileged user,
  keep the VM behind a VPN/firewall if it has internet access, and use a
  reverse proxy with TLS (`wss://`) for anything beyond localhost testing.
- Licenses: GPL-3.0 (server/webapp TS), Apache-2.0 (legacy C++), MIT/LGPL
  for libraries — see `README.md`. Don't relicense upstream code.

## If something breaks

- Build fails on `cvm-rs` → check `cargo`/`rustc` and NASM are installed.
- Webapp connects to the wrong server → check `ServerAddresses` in
  `apps/webapp/config.json` (and rebuild/restart the dev server after editing).
- Server exits immediately → read the log; usually it's `config.toml`
  (missing VM image path for QEMU mode) or port 6004 already in use.
