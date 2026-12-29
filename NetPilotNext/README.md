# NetPilot Next

Windows companion for the official Zapret bundle and AmneziaWG.

## Features
- Dark control panel; hidden Zapret preset launch and HTTPS-based strategy scoring.
- Downloads and validates the upstream Zapret bundle (`winws2.exe`).
- Built-in awgconfig.com integration using its public `/api/warp` endpoint. Generates up to three Cloudflare WARP AmneziaWG profiles per request; supports AWG 2.0 and AWG 3.1 plus UDP port selection.
- Installs a candidate as the `NetPilotWARP` Windows tunnel service, then checks the real AmneziaWG latest-handshake timestamp and Cloudflare's `warp=on` trace response. Keeps the first candidate that passes both checks.
- Optional automatic health monitoring every 60 seconds. If the managed tunnel fails its handshake/egress test, the app requests fresh candidates and replaces the config; it applies a 10-minute retry cooldown and restores the previous config if all candidates fail.
- Manual `.conf` import with validation and backup.

## Requirements and safety
- Windows x64 and the official AmneziaWG Windows client installed. Tunnel-service installation and management require Administrator privileges; the packaged EXE requests elevation.
- A generated WARP profile is a Cloudflare WARP connection, not a private VPN server. awgconfig.com performs the WARP device registration and returns the configuration. Availability depends on Cloudflare, the generator API, UDP reachability, and the local network.
- The generator's public API is called at `https://awgconfig.com/api/warp`. See [the generator source and API documentation](https://github.com/HereIamGosu/amnezia-config-gen). Its project is AGPL-3.0; NetPilot uses the documented HTTP API rather than copying its source.
- Configs and backups are stored locally in `%LOCALAPPDATA%\\NetPilot\\amnezia-configs`. They contain private keys; do not share them. Each generated profile registers a new WARP device.

Build: `pyinstaller --noconfirm --clean --onefile --windowed --uac-admin --name NetPilotNext NetPilotNext/app/netpilot.py`
