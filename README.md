# NetPilot

NetPilot 1.2.22 is a Windows GUI wrapper around upstream **zapret2 / winws2**. It focuses on making ChatGPT, Claude and Gemini load reliably, while retaining two YouTube modes.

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




## Cloudflare WARP integration

NetPilot includes the official Cloudflare WARP Windows MSI installer in the release ZIP. Use **Обход GPT + Claude** to install WARP if needed, launch its client, request a connection through `warp-cli`, and verify the actual tunnel using Cloudflare's `warp=on` trace. Use **Отключить WARP** to disconnect.

WARP is a full-device tunnel: it routes all internet traffic through Cloudflare, not only ChatGPT and Claude. The WARP engine remains a separately installed Windows service; NetPilot bundles the official installer and controls the client rather than embedding or replacing Cloudflare's proprietary service. The installer is checked for a valid Windows Installer MSI header and Cloudflare Authenticode signature during the release build. NetPilot launches the package through Windows Installer (`msiexec`), not as an EXE.

Cloudflare WARP does not provide an arbitrary country exit and does not remove a service's country/account eligibility restrictions. The DPI bypass and WARP controls remain separate: the WARP button does not silently alter the existing zapret2 profile.
