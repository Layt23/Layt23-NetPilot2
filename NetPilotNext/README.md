# NetPilot Next

Windows companion for the official Zapret Windows bundle and user-provided AmneziaWG configs.

## Features
- Dark, compact control panel.
- Downloads and validates the upstream Zapret bundle (winws2.exe).
- Starts and stops CMD/BAT presets without opening a console window.
- Automatic profile selection: tests up to eight discovered presets against HTTPS endpoints for ChatGPT, Telegram, X, Discord and Claude, then keeps the best-scoring profile.
- Imports a user-provided AmneziaWG/WireGuard .conf, checks required sections and key fields, and backs up the previously imported config before replacement.

## Important AmneziaWG limitation
NetPilot does not provide VPN servers or generate credentials. A valid config from a VPN provider is required. Imported configs are saved in %LOCALAPPDATA%\\NetPilot\\amnezia-configs\\active.conf for importing into the official AmneziaWG client. The app cannot silently replace an active tunnel inside the third-party client or guarantee that a server works without a real tunnel handshake.

Build: pyinstaller --noconfirm --clean --onefile --windowed --name NetPilotNext NetPilotNext/app/netpilot.py
