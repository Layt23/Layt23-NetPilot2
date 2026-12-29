# NetPilot 1.2.24

- Added automatic DNS-over-HTTPS configuration with Cloudflare and Google.
- Added DNS settings backup and restoration when stopping the bypass.
- Added DNS preflight and rollback on failure.
- Documented general UDP/443 QUIC handling for web traffic.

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
\n## 1.2.25\n\n- Added a bundled local DNS-over-HTTPS proxy using AdGuard dnsproxy 0.87.1.\n- Added IPv4/IPv6 loopback preflight, DNS adapter backup, and restoration around bypass activation.\n