# NetPilot

NetPilot is a Windows GUI wrapper around the upstream **zapret2 / winws2** DPI engine.

## Current profile (1.2.4)

- HTTP over TCP/80: upstream `fake_default_http` + `multisplit`.
- TLS over TCP/443: upstream `fake_default_tls` + `multidisorder`.
- QUIC over UDP/443: upstream `fake_default_quic` with **two repeats** (reduced from six in 1.2.3 to reduce fake-packet overhead and test lower startup/streaming latency).
- Process filtering is limited to browsers, Discord and Telegram. Game clients are not in the application allowlist.
- WinDivert capture is restricted to TCP 80/443 and outbound UDP 443.

The QUIC change is a lower-overhead tuning attempt, not a measured guarantee: DPI behavior varies by provider. If the provider requires more aggressive QUIC desynchronization, two repeats may reduce bypass reliability. The build pipeline validates configuration parsing and engine startup in dry-run mode; only testing on the target network can establish real-world speed and compatibility.

## Important limitations

- These are baseline strategies, not ISP-specific auto-detection.
- WinDivert captures matching port traffic at the kernel boundary before winws2 applies the process filter.
- Some services may use QUIC on non-standard ports or other UDP protocols; those are not covered.
- NetPilot is not a VPN and cannot remove geo/IP/account restrictions.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.
