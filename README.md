# NetPilot

NetPilot 1.2.11 detects when ChatGPT traffic is routed through the active VPNUS WireGuard adapter and automatically disables only the dedicated OpenAI desynchronization sections for that launch. It includes a read-only route diagnostic and preserves all YouTube Googlevideo modes.

NetPilot is a Windows GUI wrapper around the upstream **zapret2 / winws2** DPI engine.

## ChatGPT / OpenAI profile

- Dedicated TLS rules match `chatgpt.com`, `openai.com`, `oaistatic.com`, `oaiusercontent.com` and `oaistatsig.com`.
- Dedicated QUIC rules cover the same domains when Edge or another browser negotiates HTTP/3.
- OpenAI TLS and QUIC traffic is excluded from the generic TLS/QUIC profiles to prevent overlapping desynchronization chains.
- The TLS profile uses upstream `fake_default_tls` with four repeats followed by `multidisorder`; the QUIC profile uses upstream `fake_default_quic` with four repeats.
- The official ChatGPT WebSocket destination `wss://ws.chatgpt.com` is covered by the `chatgpt.com` domain rule over TCP 443.
- These rules apply only to browser processes in the existing allowlist. Game processes remain excluded.

When NetPilot starts, it checks the actual Windows route to the system-resolved `chatgpt.com` address. If that route uses the active `VPNUS` WireGuard adapter, the dedicated OpenAI TCP/TLS and QUIC desynchronization sections are omitted for that run; Googlevideo and the remaining rules are left intact. If VPNUS is not the selected route or detection fails, the OpenAI DPI sections remain enabled. The built-in **Проверить ChatGPT + VPN** button uses the Windows system resolver (including hosts), reports the source IP and selected adapter, and makes a normal HTTPS GET without forcing Cloudflare IPs. These checks do not change VPN, DNS, hosts, routes or proxy settings. NetPilot cannot remove geo/IP/account restrictions.

## YouTube profiles

- **Window Size (default):** uses the dedicated `googlevideo.com` `wssize_fixer` + `multidisorder` strategy and captures empty TCP ACKs. This mode improved playback in the user's test, but may add system-wide capture overhead on TCP 80/443.
- **Light TLS:** uses the dedicated Googlevideo TLS `multidisorder` strategy without `wssize_fixer` and without empty TCP ACK capture.
- The general TLS and QUIC profiles exclude `googlevideo.com`; the dedicated YouTube strategy is not changed in 1.2.8.

## General profile details

- HTTP over TCP/80: upstream `fake_default_http` + `multisplit`.
- General TLS over TCP/443: upstream `fake_default_tls` + `multidisorder`, excluding Googlevideo and OpenAI domains.
- General QUIC over UDP/443: upstream `fake_default_quic` with two repeats, excluding OpenAI domains.
- Process filtering is limited to browsers, Discord and Telegram. Game clients are not in the application allowlist.
- WinDivert capture is restricted to TCP 80/443 and outbound UDP 443. The default Window Size mode enables `--wf-tcp-empty` for `wssize_fixer`.

## Performance and compatibility notes

The full-flow empty-ACK capture can increase CPU usage. The process allowlist prevents game processes from being desynchronized, but matching packets are still captured by WinDivert before the application filter is applied. Stop NetPilot if CPU usage becomes excessive; the Light TLS mode avoids empty TCP ACK capture.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.
