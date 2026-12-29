# NetPilot 1.2.15

- Added an explicit emergency WinDivert unload action.
- Detects the actual Windows driver service by its WinDivert64.sys image path instead of assuming a version-specific service name.
- Emergency mode terminates all running winws.exe and winws2.exe processes, stops each discovered WinDivert driver service, and verifies the stopped state.
- Fixed locale-independent parsing of the Windows service state.


# NetPilot 1.2.17

- Reworked AI TLS/QUIC profile strategies using randomized TLS fake SNI, explicit TLS filters, and bounded first-packet processing.
- Increased fake packet counts to six for TLS and eleven for QUIC in the AI-service and general web rules.
- Preserved both YouTube modes and the emergency WinDivert shutdown behavior.


# NetPilot 1.2.18

- Added automatic monitoring of newly observed hostnames in the Windows DNS cache.
- Added per-site DNS, TCP, TLS and HTTP checks with stage-specific error explanations.
- Added manual URL/domain checks and a persistent local diagnostics log.

# NetPilot 1.2.19

- Added independent Cloudflare and Google DNS-over-HTTPS comparisons against the Windows system resolver.
- Added explicit DNS mismatch reporting without treating differing answers alone as proof of DNS spoofing.
- Fixed TCP diagnostics to use a fresh socket for each resolved IP and report the failing address and socket error.
- Added clearer guidance when the Windows DNS cache is empty or independent DoH checks are unavailable.

# NetPilot 1.2.20

- Removed automatic DNS monitoring, manual site checks, and the diagnostics log.
- Expanded ChatGPT host coverage for WebSocket, authentication, CDN, WorkOS, uploads and supporting services.


# NetPilot 1.2.26

- Removed Cloudflare WARP / SOCKS5 / PAC split routing completely.
- Removed the local DNS-over-HTTPS proxy and all automatic DNS changes.
- Added one-time startup recovery of DNS and Windows proxy settings left behind by earlier NetPilot versions.
- Returned the application to the simple zapret2 engine and its existing profiles; no VPN, external proxy or forced DNS is required.


# NetPilot 1.2.27

- Added dedicated Discord TLS and QUIC/HTTP3 desynchronization rules for Discord service domains.
- Removed catch-all HTTP, TLS and QUIC desynchronization chains so unrelated websites and game traffic are not modified by generic rules.
- Kept the existing ChatGPT, Claude, Gemini and YouTube-specific strategies.
- Documented that DNS, Windows routes and Discord voice UDP outside port 443 are not tunneled or changed.


# NetPilot 1.2.28

- Added temporary Windows NRPT rules for ChatGPT, Claude, Gemini and Discord domains, routing only their DNS lookups through Cloudflare and Google DNS-over-HTTPS.
- Preserves and restores existing DoH resolver settings on stop; removes only NetPilot-owned NRPT rules and resolver entries.
- Leaves adapter DNS settings, unrelated domain resolution and Windows routes unchanged.
