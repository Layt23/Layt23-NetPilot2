NetPilot 1.2.28

- Adds selective DNS-over-HTTPS for ChatGPT, Claude, Gemini and Discord using Windows NRPT.
- Uses Cloudflare and Google DoH only for the listed service domains. All other DNS lookups continue through the existing Windows resolver configuration.
- Temporarily saves and restores existing DoH server settings. NetPilot removes its own NRPT rules and restores prior resolver entries when stopped; startup recovery cleans up an interrupted previous session.
- Does not change network-adapter DNS addresses or Windows routes.
- Retains the targeted zapret2 TLS/QUIC profiles. This is not a VPN and does not tunnel Discord voice UDP outside port 443.
