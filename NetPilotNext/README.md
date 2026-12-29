# NetPilot Next

Windows GUI for managing the official zapret Windows bundle.

## Included in this version
- Downloads the official `bol-van/zapret-win-bundle` ZIP directly from GitHub.
- Extracts it into `%LOCALAPPDATA%/NetPilotNext/zapret-win-bundle` with ZIP path traversal checks.
- Verifies that `winws2.exe` exists before marking installation successful.
- Finds bundled CMD/BAT preset scripts and lets the user launch/stop one.
- Does not change DNS, routes, firewall, proxy, registry, or install a VPN automatically.

## Important
The app is a controller for the upstream bundle, not an independently written DPI engine. WinDivert-based interception requires elevated privileges and can conflict with security software. Review the upstream scripts and Windows security prompts before running them.

DPI bypass does not provide a foreign exit IP and cannot solve every IP-level block. AmneziaWG/WireGuard requires a separate working configuration and server.

## Upstream
- https://github.com/bol-van/zapret-win-bundle
- https://github.com/amnezia-vpn/amneziawg-windows-client/releases

## Build
`python -m pip install pyinstaller`
`pyinstaller --noconfirm --clean --onefile --windowed --name NetPilotNext NetPilotNext/app/netpilot.py`
