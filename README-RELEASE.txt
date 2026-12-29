NetPilot 1.2.3 — DPI bypass launcher for Windows x64

1. Extract the entire ZIP to a normal folder.
2. Run NetPilot.exe and approve the Windows administrator prompt.
3. Press “Включить обход”.

This release replaces the previous generic TCP chain with protocol-specific baseline chains from the zapret2 upstream examples:
- HTTP/TCP 80: fake_default_http + multisplit.
- TLS/TCP 443: fake_default_tls + multidisorder.
- QUIC/UDP 443: fake_default_quic with six repeats.

Only the listed browser, Discord and Telegram process names are included in the desynchronization profiles. Game clients are excluded from that allowlist. WinDivert still captures the selected ports at the kernel boundary before process filtering.

The package includes the upstream zapret2 v1.0.9 winws2 engine, Lua strategy libraries and required Windows runtime files.

This is a DPI circumvention tool, not a VPN. The baseline may not work with every ISP. It cannot remove geo/IP/account restrictions. Verify target websites and games on the actual network.

System: Windows 10/11 x64. Windows ARM64 is not supported.
