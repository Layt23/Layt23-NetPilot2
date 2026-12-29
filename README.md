# NetPilot

NetPilot 1.2.27 is a Windows GUI wrapper around upstream **zapret2 / winws2**. It applies DPI-desynchronization rules only to selected service domains. It is not a VPN and does not create an alternate network route.

## Supported services

Dedicated, domain-scoped TCP/TLS and QUIC/HTTP3 rules are enabled in both profiles for:

- **ChatGPT / OpenAI:** web, API, authentication, static content, uploads, WebSocket, WorkOS, Cloudflare challenge and supporting domains.
- **Claude:** `claude.ai`, `claude.com`, `anthropic.com`, `api.anthropic.com`, `claudeusercontent.com`, `claudemcpcontent.com`.
- **Gemini:** `gemini.google.com` and Gemini-specific Google API endpoints.
- **Discord:** `discord.com`, `discord.gg`, `discordapp.com`, `discordapp.net`, `discord.media`, `discordcdn.com`, `discordstatus.com`, `discord.new`, `discord.gift`.

The rules inspect matching TLS ClientHello and QUIC Initial traffic. TLS fake ClientHello packets use randomized SNI, and desynchronization is limited to the first outgoing packets of each connection.

## YouTube

- **Window Size (default):** dedicated `googlevideo.com` `wssize_fixer` + `multidisorder` strategy.
- **Light TLS:** dedicated Googlevideo TLS `multidisorder` without `wssize_fixer` or empty TCP ACK capture.

## Traffic scope and limitations

- Broad catch-all HTTP, TLS and QUIC rules have been removed.
- Only the listed AI/Discord domains and `googlevideo.com` receive DPI desynchronization. Other sites and game traffic are not routed through a tunnel or modified by these rules.
- WinDivert still observes the configured outbound TCP/UDP 443 filter, so the driver is system-wide, but unrelated packets are passed without desynchronization.
- DNS settings and Windows routes are not changed.
- Discord voice media commonly uses UDP ports outside 443. This app does not tunnel those packets; if an ISP blocks Discord voice UDP or blocks service IP addresses, this no-server approach cannot fix that.
- NetPilot cannot remove geo/IP/account restrictions or provide a different exit IP. Results depend on the ISP and filtering method. ECH or IP-based blocking may also defeat hostname-based DPI rules.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.
