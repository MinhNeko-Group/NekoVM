#!/usr/bin/env bash
# NekoVM starter — builds and runs the current CollabVM stack:
#   apps/server-ts  (backend,  http://0.0.0.0:6004 by default)
#   apps/webapp     (frontend, served on http://127.0.0.1:8080 by default)
#
# Usage:
#   ./start.sh              build (if needed) + run server and webapp
#   ./start.sh --install    only install/build, do not run
#   ./start.sh --server     only run the backend server
#   ./start.sh --webapp     only run the webapp dev server
#
# Requirements: Node.js LTS, yarn (via corepack), a Rust toolchain, NASM,
# and QEMU (unless your VM config uses a VNC connection instead).
# See AI-START.md for the full picture — or just throw this repo at an AI.

set -euo pipefail
cd "$(dirname "$0")"

SERVER_DIR="apps/server-ts"
WEBAPP_DIR="apps/webapp"
WEBAPP_PORT="${WEBAPP_PORT:-8080}"

MODE="all"
case "${1:-}" in
  --install) MODE="install" ;;
  --server)  MODE="server" ;;
  --webapp)  MODE="webapp" ;;
  "")        MODE="all" ;;
  *) echo "Unknown option: $1 (try --install | --server | --webapp)" >&2; exit 2 ;;
esac

log() { printf '\n==> %s\n' "$*"; }
die() { printf '\nERROR: %s\n' "$*" >&2; exit 1; }

command -v node  >/dev/null || die "node not found. Install Node.js LTS first."
command -v yarn  >/dev/null || { log "Enabling yarn via corepack..."; corepack enable; }
command -v cargo >/dev/null || die "cargo not found. Install a Rust toolchain: https://rustup.rs"
command -v nasm  >/dev/null || die "nasm not found. Install NASM (e.g. sudo apt install nasm)."
command -v qemu-system-x86_64 >/dev/null || \
  echo "WARNING: qemu-system-x86_64 not found — only needed if the VM config uses QEMU (not for a VNC-type VM)." >&2

# --- Configs: copy the examples on first run (never overwrite yours) -------
if [ ! -f "$SERVER_DIR/config.toml" ]; then
  log "No server config found — copying config.example.toml to config.toml"
  cp "$SERVER_DIR/config.example.toml" "$SERVER_DIR/config.toml"
  echo "    Edit $SERVER_DIR/config.toml (node name, admin/mod passwords, VM image...) before exposing it to the internet."
fi
if [ ! -f "$WEBAPP_DIR/config.json" ]; then
  log "No webapp config found — copying config.example.json to config.json"
  cp "$WEBAPP_DIR/config.example.json" "$WEBAPP_DIR/config.json"
  echo "    Edit $WEBAPP_DIR/config.json ServerAddresses to point at your server (ws://<host>:6004 by default)."
fi

# --- Install + build ---------------------------------------------------------
if [ ! -d "$SERVER_DIR/node_modules" ] || [ ! -f "$SERVER_DIR/cvmts/dist/index.js" ]; then
  log "Installing + building the server (apps/server-ts)..."
  (cd "$SERVER_DIR" && yarn install && yarn build)
fi
if [ ! -d "$WEBAPP_DIR/node_modules" ]; then
  log "Installing the webapp (apps/webapp)..."
  (cd "$WEBAPP_DIR" && yarn install)
fi

[ "$MODE" = "install" ] && { log "Install/build done. Run ./start.sh to start everything."; exit 0; }

# --- Run ---------------------------------------------------------------------
PIDS=()
cleanup() { kill "${PIDS[@]}" 2>/dev/null || true; }
trap cleanup EXIT INT TERM

if [ "$MODE" = "all" ] || [ "$MODE" = "server" ]; then
  log "Starting CollabVM server (apps/server-ts) on port 6004..."
  (cd "$SERVER_DIR" && yarn serve) &
  PIDS+=($!)
fi

if [ "$MODE" = "all" ] || [ "$MODE" = "webapp" ]; then
  log "Starting webapp dev server on http://127.0.0.1:$WEBAPP_PORT ..."
  (cd "$WEBAPP_DIR" && yarn serve --port "$WEBAPP_PORT" --host 127.0.0.1) &
  PIDS+=($!)
  echo "    Open http://127.0.0.1:$WEBAPP_PORT in your browser."
fi

log "Running. Ctrl-C stops everything."
wait
