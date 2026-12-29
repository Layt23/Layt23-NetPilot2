## NetPilot 1.2.22

- Added the official Cloudflare WARP Windows installer to the release ZIP.
- Added one-button WARP setup and connection from NetPilot: install if missing, launch the client, request connection through warp-cli, and verify the live tunnel with Cloudflare's `warp=on` endpoint.
- Added a dedicated WARP disconnect button and startup status check.
- Removed the manual SOCKS5 port and PAC configuration workflow from the main interface.
- Added Authenticode signature validation for the bundled Cloudflare installer in CI.
- Kept the existing zapret2 profiles and WinDivert emergency shutdown behavior unchanged.

WARP is a full-device tunnel, not an AI-only split tunnel. Cloudflare's client and Windows service are installed separately; NetPilot bundles the official installer and controls it.
