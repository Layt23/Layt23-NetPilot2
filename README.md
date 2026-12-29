# NetPilot

NetPilot 1.2.16 is a Windows GUI wrapper around the upstream **zapret2 / winws2** DPI engine. It focuses on making ChatGPT, Claude and Gemini load reliably, while retaining the two existing YouTube Googlevideo modes.

## AI services

Dedicated, domain-scoped TCP/TLS and QUIC/HTTP3 rules are enabled for all three services in both profiles. The rules apply system-wide; there is no process allowlist, so browser and desktop-app traffic can be handled:

- **ChatGPT:** `chatgpt.com`, `openai.com`, `auth.openai.com`, `oaistatic.com`, `oaiusercontent.com`, `oaistatsig.com`, `ws.chatgpt.com`, `chat.openai.com`, `desktop.chat.openai.com`, `challenges.cloudflare.com`, `ct.sendgrid.net`, `intercom.io`, `intercomcdn.com`.
- **Claude:** `claude.ai`, `claude.com`, `anthropic.com`, `api.anthropic.com`, `claudeusercontent.com`, `claudemcpcontent.com`.
- **Gemini:** `gemini.google.com` and Gemini-specific Google API endpoints: `geminiweb-pa.clients6.google.com`, `geminiweb-pa.clients.google.com`, `generativelanguage.googleapis.com`, `cloudaicompanion.googleapis.com`, `alkalimakersuite-pa.clients6.google.com`, `alkalimakersuite-pa.clients.google.com`.

AI service domains are excluded from generic TLS/QUIC chains to prevent overlapping strategies. The hostname cache option is omitted because these strategies inspect TLS ClientHello directly. The rules cover all processes system-wide.

## YouTube

- **Window Size (default):** dedicated `googlevideo.com` `wssize_fixer` + `multidisorder` strategy and empty TCP ACK capture.
- **Light TLS:** dedicated Googlevideo TLS `multidisorder` without `wssize_fixer` or empty TCP ACK capture.

## General profile details

- HTTP over TCP/80: upstream `fake_default_http` + `multisplit`.
- General TLS over TCP/443: upstream `fake_default_tls` + `multidisorder`, excluding Googlevideo and AI-service domains.
- General QUIC over UDP/443: upstream `fake_default_quic` with two repeats, excluding AI-service domains.
- Process filtering is limited to Chrome, Edge, Firefox, Brave, Opera, Opera GX, Vivaldi, Discord and Telegram. Game clients are not in the application allowlist.
- The default Window Size mode enables `--wf-tcp-empty`; it can add system-wide capture overhead. Use Light TLS if CPU overhead is high.

## Important

NetPilot is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions or make an unavailable service available in an unsupported country. Results depend on the ISP, VPN route and filtering method.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.
