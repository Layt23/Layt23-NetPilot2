# NetPilot

NetPilot is a Windows GUI wrapper around the upstream **zapret2 / winws2** DPI engine.

## Current profile (1.2.3)

The profile is based on the official zapret2 example chains and separates the protocols:

- HTTP over TCP/80: `fake_default_http` followed by `multisplit`.
- TLS over TCP/443: `fake_default_tls` followed by `multidisorder`.
- QUIC Initial over UDP/443: `fake_default_quic` with six repeats.
- Process filtering is applied to browsers, Discord and Telegram only. Game clients are not in the application allowlist.
- WinDivert capture is restricted to TCP 80/443 and outbound UDP 443.

The previous single TCP chain was too generic: it mixed HTTP and TLS payload matching and used only a bare multisplit action. This release uses separate protocol-specific chains from upstream examples.

## Important limitations

- These are baseline strategies, not ISP-specific auto-detection. A strategy may still fail on a particular provider.
- WinDivert captures matching port traffic at the kernel boundary before winws2 applies the process filter.
- Some services may use QUIC on non-standard ports or other UDP protocols; those are not covered.
- NetPilot is not a VPN and cannot remove geo/IP/account restrictions.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.
