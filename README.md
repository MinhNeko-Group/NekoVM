# NekoVM

**NekoVM** is a single monorepo that collects everything ComputerNewb has made
public for **CollabVM** — the website that lets people take turns controlling
virtual machines with complete strangers on the internet — under the
`MinhNeko-Group` organization.

This repository is a fork / mirror collection, not a rewrite. The original
code is by ComputerNewb and contributors; each component keeps its original
license (see [Licensing](#licensing)). Flagship upstream instance:
<https://computernewb.com/collab-vm/>

## Layout

| Path | What it is | Upstream |
| --- | --- | --- |
| `apps/server-ts` | CollabVM backend server in TypeScript (with Rust modules in `cvm-rs`). The current, actively used server. Drop-in replacement for the old C++ 1.2.11 server. | [computernewb/collabvm-1.2.ts](https://github.com/computernewb/collabvm-1.2.ts) |
| `apps/webapp` | The public web frontend / viewer for the TypeScript server. | [computernewb/collab-vm-1.2-webapp](https://github.com/computernewb/collab-vm-1.2-webapp) |
| `apps/webapp-agents` | Webapp variant with MS Agent chat characters (`agentchat/`). | [computernewb/collab-vm-1.2-webapp-agents](https://github.com/computernewb/collab-vm-1.2-webapp-agents) |
| `apps/auth-server` | CollabVM authentication server (C#). | [collabvm/CollabVMAuthServer](https://git.computernewb.com/collabvm/CollabVMAuthServer) (Forgejo) |
| `apps/auth-home` | Home of the CollabVM Auth Server and its webapp. | [collabvm/auth](https://git.computernewb.com/collabvm/auth) (Forgejo) |
| `apps/auth-admin-panel` | Admin panel for the auth server. | [collabvm/collabvm-auth-admin-panel](https://git.computernewb.com/collabvm/collabvm-auth-admin-panel) (Forgejo) |
| `apps/collabvm95` | "The Next Generation of CollabVM" (C#). | [computernewb/collabvm95](https://git.computernewb.com/computernewb/collabvm95) (Forgejo) |
| `legacy/server-cpp-1.2.11` | Original CollabVM 1.2.11 C++ server (archived upstream). | [computernewb/collab-vm-server-1.2](https://github.com/computernewb/collab-vm-server-1.2) |
| `legacy/agent-cpp` | CollabVM Agent in C++ (archived upstream). | [computernewb/collab-vm-agent-1.2](https://github.com/computernewb/collab-vm-agent-1.2) |
| `legacy/webapp-classic` | Classic (old) web backend/frontend. | [computernewb/collab-vm-classic-web-app](https://github.com/computernewb/collab-vm-classic-web-app) |
| `legacy/webapp-admin` | Old admin panel web app. | [computernewb/collab-vm-admin-web-app-1.2](https://github.com/computernewb/collab-vm-admin-web-app-1.2) |
| `experimental/cvm12-rs` | CollabVM 1.2 server written in Rust, for learning and fun. | [collabvm/cvm12-rs](https://git.computernewb.com/collabvm/cvm12-rs) (Forgejo) |
| `experimental/cvm1.2-csharp` | CollabVM 1.2 server in C# / .NET 8 with AOT compilation. | [collabvm/cvm1.2-csharp](https://git.computernewb.com/collabvm/cvm1.2-csharp) (Forgejo) |
| `experimental/socketcomputer` | socket.io-computer: Anniversary Edition — facade version of socket.computer. | [collabvm/socketcomputer](https://git.computernewb.com/collabvm/socketcomputer) (Forgejo) |
| `experimental/collabbot` | CollabBot (C#). | [computernewb/collabbot](https://git.computernewb.com/computernewb/collabbot) (Forgejo) |
| `packages/binary-protocol` | The CollabVM 1.2 binary protocol definitions (TypeScript). Also vendored as pinned submodules inside `apps/server-ts`, `apps/webapp` and `apps/webapp-agents` at exactly the commits upstream pins. | [computernewb/collab-vm-1.2-binary-protocol](https://github.com/computernewb/collab-vm-1.2-binary-protocol) |
| `libs/collabvm-core` | Core library for CollabVM (C++). | [computernewb/collabvm-core](https://github.com/computernewb/collabvm-core) |
| `libs/collabvm-qmp` | Sane QMP library for C++/Boost.Asio. **Empty upstream** — the repository has no commits yet; kept as a placeholder so the collection is complete. | [computernewb/collabvm-qmp](https://github.com/computernewb/collabvm-qmp) |
| `libs/nodejs-rfb` | Pure Node.js RFC 6143 (RFB/VNC) client implementation, no external dependencies. | [computernewb/nodejs-rfb](https://github.com/computernewb/nodejs-rfb) |
| `libs/asiochan` | Go-like channels for ASIO C++20 coroutines. | [computernewb/asiochan](https://github.com/computernewb/asiochan) |
| `libs/jpeg-turbo` | jpeg-turbo npm library with private fixes for CollabVM TS. | [computernewb/jpeg-turbo](https://github.com/computernewb/jpeg-turbo) |
| `libs/vnc-rs` | Asynchronous VNC client protocol implementation (Rust, fork for CollabVM TS). | [computernewb/vnc-rs](https://github.com/computernewb/vnc-rs) |
| `libs/plugin-api` | CollabVM 3.0 Plugin API, also provides vendored versions of libraries used across boundaries. | [computernewb/collab-vm-plugin-api](https://github.com/computernewb/collab-vm-plugin-api) |
| `libs/superqemu` | QEMU supervision library for Node.js. | [computernewb/superqemu](https://git.computernewb.com/computernewb/superqemu) (Forgejo) |
| `infra/nftables` | nftables configuration for CollabNet. | [collabvm/nftables](https://git.computernewb.com/collabvm/nftables) (Forgejo) |
| `infra/cert-installer` | CollabNet certificate installer (C#). | [collabvm/CollabnetCertInstaller](https://git.computernewb.com/collabvm/CollabnetCertInstaller) (Forgejo) |
| `infra/software-updater` | CollabNet software updater (Python). | [collabvm/collabnet-software-updater](https://git.computernewb.com/collabvm/collabnet-software-updater) (Forgejo) |
| `infra/geolite` | GeoLite helper (TypeScript). | [computernewb/geolite](https://git.computernewb.com/computernewb/geolite) (Forgejo) |
| `docs/collabvm3-protocol` | CollabVM 3 protocol notes. | [collabvm/collabvm3-protocol](https://git.computernewb.com/collabvm/collabvm3-protocol) (Forgejo) |

Submodules (pinned at the exact commits upstream pins):

- `apps/server-ts/collab-vm-1.2-binary-protocol` → `82b3d83`
- `apps/webapp/collab-vm-1.2-binary-protocol` → `d85138e`
- `apps/webapp-agents/collab-vm-1.2-binary-protocol` → `cfe9acc`
- `libs/collabvm-core/third_party/expected` → `b74fecd` ([TartanLlama/expected](https://github.com/TartanLlama/expected))
- `legacy/server-cpp-1.2.11/vendor/sqlite_orm` → `482c6dc` ([fnc12/sqlite_orm](https://github.com/fnc12/sqlite_orm))
- `libs/jpeg-turbo/deps/libjpeg-turbo` → `c5f269e` ([libjpeg-turbo/libjpeg-turbo](https://github.com/libjpeg-turbo/libjpeg-turbo))

## Quick start (the current stack)

You need: Node.js LTS, a Rust toolchain, NASM, and QEMU (unless you only use a
VNC connection as the VM). Full upstream instructions live in
[`apps/server-ts/README.md`](apps/server-ts/README.md) and
[`apps/webapp/README.md`](apps/webapp/README.md).

```sh
git clone --recurse-submodules https://github.com/MinhNeko-Group/NekoVM.git
cd NekoVM/apps/server-ts
cp config.example.toml config.toml   # then edit it
yarn && yarn build && yarn serve

# in another terminal:
cd ../webapp
cp config.example.json config.json   # then edit it
yarn && yarn build                   # serve dist/ from your webroot
```

Hosting requirements (upstream): modern Linux (Debian/Arch officially
targeted), roughly 4–8 GB RAM, and hardware-assisted virtualization (KVM) —
without KVM the VM will be very, very slow. Run the server as a
deprivileged user with as few permissions as possible, and consider putting
the VM behind a VPN: anyone on the internet can do anything from the VM's IP
address.

## Licensing

Each component keeps the license it was published under upstream:

- **GPL-3.0** — `apps/server-ts`, `apps/webapp`, `apps/webapp-agents`,
  `libs/collabvm-core`
- **Apache-2.0** — `legacy/server-cpp-1.2.11`, `legacy/agent-cpp`,
  `legacy/webapp-classic`, `legacy/webapp-admin`, `libs/vnc-rs`
- **LGPL-3.0** — `libs/plugin-api`
- **MIT** — `libs/nodejs-rfb`, `libs/asiochan`
- Components without an explicit license file upstream (`packages/binary-protocol`,
  Forgejo-hosted components, …) are included verbatim under their upstream
  terms; see each directory and [UPSTREAM.md](UPSTREAM.md).

If you distribute a modified build, the GPL/LGPL components require you to
release the corresponding source under the same license. Simply running a
modified instance privately does not trigger that obligation.

## Upstream

See [UPSTREAM.md](UPSTREAM.md) for the full source map with exact upstream
commits this snapshot was taken from, and for the public ComputerNewb
repositories that are intentionally **not** vendored here.
