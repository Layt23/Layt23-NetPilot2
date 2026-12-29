# NetPilot 1.2.14

- Fixed full shutdown so NetPilot stops the WinDivert 2.2 driver service after terminating winws2 and releasing its handles.
- Added a bounded service-state check and a visible failure if Windows cannot unload the driver, for example because another process still uses it.

# NetPilot 1.2.13

- Added a “Полностью закрыть” button that stops the NetPilot winws2 engine and its child processes, verifies process exit, releases its WinDivert handles, and then closes the application.
- If the engine cannot be stopped, the application stays open and reports the failure instead of silently exiting.
- Clarified that a WinDivert driver shared with other software is not forcibly stopped.

# NetPilot 1.2.12

- Added dedicated TLS/TCP and QUIC/HTTP3 desynchronization rules for Claude and Gemini alongside the existing ChatGPT rules.
- Added Claude service/CDN domains and Gemini web/API endpoints to the dedicated AI-service rules.
- Excluded all three AI-service domain groups from generic TLS/QUIC rules to prevent overlapping strategies.
- Removed VPN route detection and the unused DNS/ChatGPT diagnostic controls; AI-service rules are now enabled directly when the selected profile starts.
- Simplified the application interface while preserving both Googlevideo modes.

# NetPilot 1.2.11

- Completed the VPNUS-aware ChatGPT integration with an in-app route diagnostic and startup-time route detection.
- When the system route to chatgpt.com:443 selects the active VPNUS WireGuard adapter, NetPilot omits only the dedicated OpenAI TCP/TLS and QUIC desynchronization sections for that launch.
- Preserved the generic HTTP/TLS/QUIC rules and both Googlevideo modes; if VPNUS is not the selected route or route detection fails, existing OpenAI DPI rules remain enabled.
- The ChatGPT check uses Windows system DNS/hosts and the normal routing table; it does not pin Cloudflare IPs or change VPN, DNS, hosts, routes or proxy settings.

# NetPilot 1.2.10

- Added automatic route-aware handling for ChatGPT/OpenAI traffic at startup.
- When the system-resolved `chatgpt.com:443` route is confirmed to use the active `VPNUS` WireGuard adapter, NetPilot skips only the dedicated OpenAI TCP/TLS and QUIC desynchronization sections for that launch.
- This prevents the DPI engine from injecting OpenAI fake/desync packets into ChatGPT traffic already routed through the user's VPN, while preserving Googlevideo strategies and the remaining HTTP/TLS/QUIC rules.
- If VPNUS is not the selected route or route detection fails, the existing OpenAI DPI rules remain enabled.
- Retained the read-only ChatGPT route diagnostic added in 1.2.9; no VPN, DNS, hosts, route or proxy settings are modified.

# NetPilot 1.2.9

- Added an in-app ChatGPT connectivity check that uses the Windows system resolver, including the active hosts file mapping, and the normal Windows routing table.
- The check reports the actual local source address and network adapter selected for TCP/443, including whether traffic is using the user's active VPNUS WireGuard adapter.
- Added a normal HTTPS GET check for chatgpt.com without forcing Cloudflare IP addresses or changing VPN, DNS, hosts, routes, proxy settings, or DPI profiles.
- Kept both existing Googlevideo strategies and all ChatGPT/OpenAI desynchronization profile rules unchanged.

# NetPilot 1.2.8

- Added dedicated domain-scoped TCP/TLS desynchronization for ChatGPT/OpenAI domains, including `ws.chatgpt.com` WebSocket connections over TCP 443.
- Added a separate QUIC/HTTP3 strategy for the same OpenAI domain set.
- Excluded OpenAI domains from the generic TLS and QUIC chains so only the dedicated rules process those connections.
- Kept the existing Googlevideo Window Size and Light TLS strategies unchanged.

# NetPilot 1.2.7

- Added an in-app CDN DNS diagnostic for YouTube video hostnames.
- Compares the Windows system resolver with Google Public DNS-over-HTTPS and Cloudflare DNS-over-HTTPS.
- Reports DNS outcomes such as successful A records, NXDOMAIN, SERVFAIL, HTTP errors and timeouts.
- The diagnostic accepts an exact CDN hostname copied from a browser error, or checks googlevideo.com when the field is empty.
- DNS checks are read-only: they do not change Windows DNS settings, routes, proxy settings or game traffic.
- Disabled profile switching while the DPI engine is running so the selected profile cannot be confused with the active one.

Important: NXDOMAIN for a particular CDN hostname means the queried DNS resolver says that exact name does not exist. NetPilot does not invent or pin CDN IP addresses; the diagnostic helps distinguish an invalid/stale hostname from a local resolver or DNS transport problem.

# NetPilot 1.2.6

- Added a GUI selector for two Googlevideo strategies: existing Window Size (`wssize_fixer`) and a lighter TLS-only mode.
- Added `profiles/web-light.conf`, which omits `wssize_fixer` and empty TCP ACK capture while retaining domain-scoped Googlevideo TLS desynchronization.
- Kept Window Size as the default to preserve the user's better playback result.
- Added CI dry-run validation for both profiles and updated version metadata.

# NetPilot 1.2.5

- Added a dedicated `googlevideo.com` TCP profile using zapret2's built-in `wssize_fixer` and `multidisorder`.
- Excluded `googlevideo.com` from the generic TLS profile so the two strategies do not overlap.
- Enabled hostname-to-IP caching required for domain-filtered zero-phase handling.
- Enabled `--wf-tcp-empty=1`, required by zapret2's Windows `wssize_fixer` implementation to observe the connection and restore TCP window size.
- Kept QUIC at two repeats and retained the browser/Discord/Telegram process allowlist.
- Updated UI, documentation and CI validation.

Performance note: empty TCP ACK capture can materially increase CPU usage on Windows. WinDivert captures matching port traffic before winws2 applies the process filter; games are excluded from desynchronization, but capture overhead is not limited to browser processes. Stop NetPilot if CPU usage becomes excessive.

This is a targeted Googlevideo strategy based on zapret2 documentation, not a guarantee for every ISP. It requires real-world testing on the target network.

## NetPilot 1.2.4

- Reduced QUIC fake-packet repeats from 6 to 2 to lower packet overhead and test faster YouTube video startup/streaming.
- Kept upstream HTTP and TLS strategy chains unchanged.
- Kept process allowlisting limited to browsers, Discord and Telegram.

## NetPilot 1.2.3

- Replaced the generic TCP strategy with upstream zapret2 example chains for HTTP, TLS and QUIC.
- HTTP/80 uses `fake_default_http` + `multisplit`.
- TLS/443 uses `fake_default_tls` + `multidisorder`.
- QUIC/UDP 443 used `fake_default_quic` with six repeats.

## NetPilot 1.2.2

- Fixed winws2 startup by passing profile options directly through .NET ArgumentList instead of an @config file.

## NetPilot 1.2.1

- Corrected profile parsing and added startup checks.

## NetPilot 1.2.0

- Added a separate UDP 443 profile for QUIC/HTTP3 Initial packets.
- Used `fake_default_quic` with two repeats.

## NetPilot 1.1.1

- GUI launcher for upstream zapret2 v1.0.9 / winws2 with process-scoped TCP HTTP/TLS profile.

## NetPilot 1.1.0

- Replaced passive monitoring with a GUI launcher for zapret2 / winws2.
- Bundles upstream Windows x64 engine, Lua strategy libraries and runtime files.
