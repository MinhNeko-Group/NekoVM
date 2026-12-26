# Upstream sources

NekoVM is a collection of ComputerNewb's public CollabVM-related work. Every
component below was copied verbatim (only its `.git` directory was dropped)
from the upstream repository at the listed commit. Submodules are pinned at
the exact commits the upstream superprojects pin.

Snapshot date: 2026-12-26.

## GitHub — github.com/computernewb

| Upstream repo | Local path | Branch | Commit | License (upstream) |
| --- | --- | --- | --- | --- |
| [collabvm-1.2.ts](https://github.com/computernewb/collabvm-1.2.ts) | `apps/server-ts` | `master` | `e049676689e607ffabee88122f8454f9eb8d0fec` | GPL-3.0 |
| [collab-vm-1.2-webapp](https://github.com/computernewb/collab-vm-1.2-webapp) | `apps/webapp` | `master` | `6d23e0a7064eab3ad3c77a90bf8854d091df9654` | GPL-3.0 |
| [collab-vm-1.2-webapp-agents](https://github.com/computernewb/collab-vm-1.2-webapp-agents) | `apps/webapp-agents` | `agents` | `9e9865e82549048aa67ff793266614c7d7682e2b` | GPL-3.0 |
| [collab-vm-1.2-binary-protocol](https://github.com/computernewb/collab-vm-1.2-binary-protocol) | `packages/binary-protocol` | `master` | `d85138eb0ddfe1f10d751e3074cebf8189660cf3` | none stated |
| [collab-vm-server-1.2](https://github.com/computernewb/collab-vm-server-1.2) | `legacy/server-cpp-1.2.11` | `release/1.2.11` | `361a241db63c1f3ef42e6f1c3364868c869333c3` | Apache-2.0 |
| [collab-vm-agent-1.2](https://github.com/computernewb/collab-vm-agent-1.2) | `legacy/agent-cpp` | `master` | `f0d850148c4b377daadcf26d4f9194fe54b10a30` | Apache-2.0 |
| [collab-vm-classic-web-app](https://github.com/computernewb/collab-vm-classic-web-app) | `legacy/webapp-classic` | `master` | `24ec00a270ef25f8792e3b4cd4a73d19c5e89629` | Apache-2.0 |
| [collab-vm-admin-web-app-1.2](https://github.com/computernewb/collab-vm-admin-web-app-1.2) | `legacy/webapp-admin` | `master` | `745db35516fb9575aac0be794da3f9cbce282366` | Apache-2.0 |
| [collabvm-core](https://github.com/computernewb/collabvm-core) | `libs/collabvm-core` | `master` | `2ac9c2ad8c3f26efedb1c91e0ef9e58b1fe8178f` | GPL-3.0 |
| [collabvm-qmp](https://github.com/computernewb/collabvm-qmp) | `libs/collabvm-qmp` | `main` | *(empty repository upstream — no commits)* | none stated |
| [nodejs-rfb](https://github.com/computernewb/nodejs-rfb) | `libs/nodejs-rfb` | `main` | `a7e2268458aaeffa843f4da73364ffc69da6d2ec` | MIT |
| [asiochan](https://github.com/computernewb/asiochan) | `libs/asiochan` | `master` | `6330c7764ee162aa3db483806df4f6263455bec0` | MIT |
| [jpeg-turbo](https://github.com/computernewb/jpeg-turbo) | `libs/jpeg-turbo` | `master` | `6718ec1fc12aeccdb1b1490a7a258f24e8f83164` | NOASSERTION (see its `LICENSE`) |
| [vnc-rs](https://github.com/computernewb/vnc-rs) | `libs/vnc-rs` | `main` | `f238a4e65b788403226d9c68da9b29a6fb942c1e` | Apache-2.0 / MIT |
| [collab-vm-plugin-api](https://github.com/computernewb/collab-vm-plugin-api) | `libs/plugin-api` | `master` | `02388d49204335c45d103b379ca8ae86aa339471` | LGPL-3.0 |
| [collab-vm](https://github.com/computernewb/collab-vm) | — (details page; its content is folded into this README) | `master` | `d411f7edab5b769e511d1bbb8fdef2814f36c686` | none stated |

Pinned submodules inside the components above:

| Superproject | Submodule path | Upstream | Commit |
| --- | --- | --- | --- |
| `apps/server-ts` | `collab-vm-1.2-binary-protocol` | computernewb/collab-vm-1.2-binary-protocol | `82b3d833d9e4b9d55b3079db77769f54829571e4` |
| `apps/webapp` | `collab-vm-1.2-binary-protocol` | computernewb/collab-vm-1.2-binary-protocol | `d85138eb0ddfe1f10d751e3074cebf8189660cf3` |
| `apps/webapp-agents` | `collab-vm-1.2-binary-protocol` | computernewb/collab-vm-1.2-binary-protocol | `cfe9acc60b87ab26cf8612398c734c8caad426b8` |
| `libs/collabvm-core` | `third_party/expected` | TartanLlama/expected | `b74fecd4448a1a5549402d17ddc51e39faa5020c` |
| `legacy/server-cpp-1.2.11` | `vendor/sqlite_orm` | fnc12/sqlite_orm | `482c6dc517968b193d596b9be63a0abf4f260613` |
| `libs/jpeg-turbo` | `deps/libjpeg-turbo` | libjpeg-turbo/libjpeg-turbo | `c5f269eb9665435271c05fbcaf8721fa58e9eafa` |

## Forgejo — git.computernewb.com

| Upstream repo | Local path | Branch | Commit |
| --- | --- | --- | --- |
| [collabvm/CollabVMAuthServer](https://git.computernewb.com/collabvm/CollabVMAuthServer) | `apps/auth-server` | `master` | `ac6419129ed070daa4620b8241101e16285ecdf2` |
| [collabvm/auth](https://git.computernewb.com/collabvm/auth) | `apps/auth-home` | `main` | `416d287cc34c9bf0e6eef5157c113c5a61db8f22` |
| [collabvm/collabvm-auth-admin-panel](https://git.computernewb.com/collabvm/collabvm-auth-admin-panel) | `apps/auth-admin-panel` | `master` | `a33ac40820114184e36a49535d800de400ef3028` |
| [computernewb/collabvm95](https://git.computernewb.com/computernewb/collabvm95) | `apps/collabvm95` | `master` | `82b320d4edd2923e8bb283e0c449a4dc58de2429` |
| [computernewb/MSAgent-Chat](https://git.computernewb.com/computernewb/MSAgent-Chat) | — **not vendored** (removed on request; the agents webapp still references it as a submodule upstream) | `master` | `8d2aa6590a53b2506fde6eb4e85506c2f4b935c7` |
| [collabvm/cvm12-rs](https://git.computernewb.com/collabvm/cvm12-rs) | `experimental/cvm12-rs` | `main` | `0bb73e1194c6016307d1d865569ed901f10a06c0` |
| [collabvm/cvm1.2-csharp](https://git.computernewb.com/collabvm/cvm1.2-csharp) | `experimental/cvm1.2-csharp` | `master` | `aaadacf0a21db1da4c23d4546a240c04eeef510e` |
| [collabvm/socketcomputer](https://git.computernewb.com/collabvm/socketcomputer) | `experimental/socketcomputer` | `main` | `86f4eee5859db1101a2e193f97886b25aac439bb` |
| [computernewb/collabbot](https://git.computernewb.com/computernewb/collabbot) | `experimental/collabbot` | `master` | `c2a53464a2321bf2a43e07b25254e3cfd37fece2` |
| [computernewb/superqemu](https://git.computernewb.com/computernewb/superqemu) | `libs/superqemu` | `main` | `84b4b51e82b969a5262ea24e49f859e9d72a576f` |
| [collabvm/nftables](https://git.computernewb.com/collabvm/nftables) | `infra/nftables` | `master` | `1b5d413ec3778a4789a722799fcce34775ba28b6` |
| [collabvm/CollabnetCertInstaller](https://git.computernewb.com/collabvm/CollabnetCertInstaller) | `infra/cert-installer` | `master` | `4c6efb9277c988a76b0078fad8325f4ce3b257d6` |
| [collabvm/collabnet-software-updater](https://git.computernewb.com/collabvm/collabnet-software-updater) | `infra/software-updater` | `master` | `28cfadbf1dc0d0aea8014d591f2cbc56a63d6bf1` |
| [computernewb/geolite](https://git.computernewb.com/computernewb/geolite) | `infra/geolite` | `master` | `f4e343d70fb467842fa0e56e8f4531e84c819fd8` |
| [collabvm/collabvm3-protocol](https://git.computernewb.com/collabvm/collabvm3-protocol) | `docs/collabvm3-protocol` | `master` | `e1e4daa66a5bbd5fdf243f3453e06a18b193c68e` |

## Public but intentionally not vendored

These are public ComputerNewb repositories that are not part of the CollabVM
server/webapp stack itself, so they were left out of this monorepo:

- `computernewb/.github` — org profile README and a `.clang-format` file.
- `computernewb/thunderbird-autoconfig-gen` — Thunderbird autoconfig generator.
- `collabvm/r3` — fork of `c9s/r3` (C library); a generic dependency, not
  CollabVM-specific.
- `collabvm/e2guardian` — e2guardian block lists used by CollabNet
  (large data lists, ~33 MB repository size).
- `computernewb/nginx-cn` — customized NGINX build scripts.
- `computernewb/MSNRedirector`, `computernewb/MSN-Patched-Binaries`,
  `computernewb/SAPIServer`, `computernewb/AnyOSInstallBotJS`,
  `computernewb/ntptg`, `computernewb/whitelister-eternal`,
  `computernewb/resty-whitelister`, `computernewb/binlserver`,
  `computernewb/ssh-notify` — other projects (MSN-related bots/services,
  whitelister, NTP, SSH notify, …), not CollabVM server components.
- `computernewb/vncresolver-webapp` — empty repository upstream (no commits).

If you want any of these added, open an issue or a pull request.
