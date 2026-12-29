# NetPilot 1.2.21

- Added AI-only split routing for ChatGPT/OpenAI and Claude/Anthropic through the Cloudflare WARP desktop client's local SOCKS5 proxy.
- Added a Windows PAC profile that sends only the selected AI domains through WARP and sends all other domains directly.
- Added a SOCKS5 handshake and ChatGPT TCP/443 preflight before enabling the route.
- Added backup and restoration of the previous Windows proxy settings when the route is disabled or NetPilot closes.
- Kept the existing zapret2 profiles, YouTube modes, and WinDivert emergency shutdown.

This feature requires Cloudflare WARP with its local SOCKS5 proxy enabled. NetPilot is not itself a VPN, and consumer WARP does not provide an arbitrary country exit or remove country/account eligibility restrictions.
