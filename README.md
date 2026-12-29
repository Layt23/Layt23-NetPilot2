# NetPilot

NetPilot 1.2.24 is a Windows GUI wrapper around upstream **zapret2 / winws2**. It focuses on making ChatGPT, Claude and Gemini load reliably, while retaining two YouTube modes.

## AI services

Dedicated, domain-scoped TCP/TLS and QUIC/HTTP3 rules are enabled for all three services in both profiles. The rules apply system-wide; there is no process allowlist, so browser and desktop-app traffic can be handled:

- **ChatGPT:** OpenAI web, API, authentication, static-content, upload, WebSocket, WorkOS, Cloudflare challenge and supporting telemetry domains listed in the profile.
- **Claude:** `claude.ai`, `claude.com`, `anthropic.com`, `api.anthropic.com`, `claudeusercontent.com`, `claudemcpcontent.com`.
- **Gemini:** `gemini.google.com` and Gemini-specific Google API endpoints: `geminiweb-pa.clients6.google.com`, `geminiweb-pa.clients.google.com`, `generativelanguage.googleapis.com`, `cloudaicompanion.googleapis.com`, `alkalimakersuite-pa.clients6.google.com`, `alkalimakersuite-pa.clients.google.com`.

AI service domains are excluded from generic TLS/QUIC chains to prevent overlapping strategies. TLS fake ClientHello packets use randomized SNI, and the desync rules are limited to the first outgoing packets of each connection. The rules cover all processes system-wide.

## YouTube

- **Window Size (default):** dedicated `googlevideo.com` `wssize_fixer` + `multidisorder` strategy and empty TCP ACK capture.
- **Light TLS:** dedicated Googlevideo TLS `multidisorder` without `wssize_fixer` or empty TCP ACK capture.

## General profile details

- HTTP over TCP/80: upstream `fake_default_http` + `multisplit`.
- General TLS over TCP/443: upstream `fake_default_tls` + `multidisorder`, excluding Googlevideo and AI-service domains.
- General QUIC over UDP/443: upstream `fake_default_quic` with eleven repeats, excluding AI-service domains.
- The rules are system-wide; there is no process allowlist.
- The default Window Size mode enables `--wf-tcp-empty`; it can add system-wide capture overhead. Use Light TLS if CPU overhead is high.

## Important

NetPilot is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions or make an unavailable service available in an unsupported country. Results depend on the ISP, VPN route and filtering method.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.




## AI-only split routing via Cloudflare WARP

NetPilot can route only ChatGPT and Claude domains through the Cloudflare WARP desktop client's local SOCKS5 proxy. All other domains are returned as `DIRECT` by a Windows PAC file.

1. In Cloudflare WARP, open **Preferences → Advanced → Configure Proxy**.
2. Enable the local proxy, select **SOCKS5**, and set port **40000** (or enter the same port in NetPilot).
3. Select **WARP via Local Proxy** in the WARP connection modes and connect WARP.
4. In NetPilot, click **Маршрутизация GPT + Claude**. NetPilot checks the SOCKS5 handshake and a TCP connection to `chatgpt.com:443` before applying the PAC setting.
5. Click **Отключить AI-маршрут** or close NetPilot to restore the previous Windows proxy settings.

The PAC routes ChatGPT/OpenAI and Claude/Anthropic domains, including their authentication, static-content and user-content subdomains, through the local SOCKS5 proxy. Everything else bypasses it. If the local proxy stops responding, the AI domains do not silently fall back to a direct connection.

This requires the Cloudflare WARP desktop client and its local proxy feature. It is not a standalone VPN implementation. Consumer WARP does not provide an arbitrary country exit and cannot bypass a service's country/account eligibility restrictions.


## DNS-over-HTTPS and UDP/QUIC bypass

When the main bypass button is pressed, NetPilot saves DNS server settings for active physical network adapters and switches them to encrypted DNS-over-HTTPS (DoH). Cloudflare and Google resolvers are configured with automatic DoH upgrade and no plaintext UDP fallback. Original DNS servers are restored when the engine is stopped, the application closes, or the engine exits unexpectedly. A backup is kept under %LOCALAPPDATA%\\NetPilot\\dns-backup.json for recovery if Windows refuses restoration.

Both profiles include system-wide outbound UDP/443 capture and dedicated QUIC/HTTP/3 desynchronization for ChatGPT/OpenAI, Claude/Anthropic, Gemini and generic web traffic. Generic TLS and QUIC rules apply to other hostnames as well; no Russia-only domain list is required for those rules. DNS-over-HTTPS protects DNS resolution separately from UDP/443 QUIC handling.

DoH requires a Windows version with the built-in DnsClient DoH cmdlets (Windows 11 and supported Windows 10 builds) and working access to at least one configured resolver. If neither Cloudflare nor Google DoH is reachable, NetPilot rolls back the DNS change and does not start the bypass engine.
