# NetPilot Next

Windows controller scaffold for a user-installed Zapret2 package and optional AmneziaWG/WireGuard profile.

## Boundaries
- Zapret2 is a DPI circumvention engine, not a VPN. It does not provide a foreign exit IP and cannot by itself defeat IP-level blocking.
- AmneziaWG/WireGuard requires a working server configuration. This app does not provide free VPN servers.
- The app does not change DNS, routes, firewall rules, proxy settings, or registry values.

## Run
Install Python 3.11+ and run `python app/netpilot.py`.

## Build EXE
`python -m pip install pyinstaller`
`pyinstaller --noconfirm --clean --onefile --windowed --name NetPilotNext app/netpilot.py`

Official sources:
- Zapret2: https://github.com/bol-van/zapret2/releases
- AmneziaWG: https://github.com/amnezia-vpn/amneziawg-windows-client/releases
