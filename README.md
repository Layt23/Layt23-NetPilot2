# NetPilot

NetPilot 1.2.9 adds a read-only ChatGPT route diagnostic that respects the Windows hosts file and normal routing, and shows whether traffic actually uses the VPNUS WireGuard adapter. Existing ChatGPT/OpenAI DPI profiles and YouTube Googlevideo modes are retained.

NetPilot is a Windows GUI wrapper around the upstream **zapret2 / winws2** DPI engine.

## ChatGPT / OpenAI profile (unchanged in 1.2.9)

- Dedicated TLS rules match `chatgpt.com`, `openai.com`, `oaistatic.com`, `oaiusercontent.com` and `oaistatsig.com`.
- Dedicated QUIC rules cover the same domains when Edge or another browser negotiates HTTP/3.
- OpenAI TLS and QUIC traffic is excluded from the generic TLS/QUIC profiles to prevent overlapping desynchronization chains.
- The TLS profile uses upstream `fake_default_tls` with four repeats followed by `multidisorder`; the QUIC profile uses upstream `fake_default_quic` with four repeats.
- The official ChatGPT WebSocket destination `wss://ws.chatgpt.com` is covered by the `chatgpt.com` domain rule over TCP 443.
- These rules apply only to browser processes in the existing allowlist. Game processes remain excluded.

This is a targeted DPI strategy, not a guarantee for every ISP or VPN route. The built-in **Проверить ChatGPT + VPN** diagnostic uses the Windows system resolver (including the hosts file), makes a normal HTTPS GET without forcing Cloudflare IPs, and reports the source IP and network adapter selected for TCP/443. It is read-only and does not change VPN, DNS, hosts, routes, proxy settings or DPI profiles. A successful root-page response does not prove that Edge's WebSocket, static assets or API requests are all reachable. NetPilot cannot remove geo/IP/account restrictions.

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
