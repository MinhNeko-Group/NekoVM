#!/bin/bash
cd "$(dirname "$0")"
git reset --hard
git clean -fd
git pull
nft -f /etc/nftables.conf
