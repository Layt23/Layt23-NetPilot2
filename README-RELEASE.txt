NetPilot 1.2.2 — DPI bypass launcher for Windows x64

1. Extract the entire ZIP to a normal folder.
2. Run NetPilot.exe and approve the Windows administrator prompt.
3. Press “Включить обход”.

Important startup fix: NetPilot no longer passes an @config file to winws2. It reads each profile line and passes it as a separate process argument. This avoids the winws2 shell-style wordexp config-file parser that rejected the previous profile on some Windows installations.

The package includes the upstream zapret2 v1.0.9 winws2 engine, Lua strategy libraries and required Windows runtime files.

The profile applies TCP HTTP/TLS and UDP QUIC/HTTP3 handling only to the listed browser, Discord and Telegram process names. QUIC handling is limited to QUIC Initial packets on outbound UDP 443. Other processes, including game clients, are excluded from desynchronization handling by the process filter.

This is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions. Results depend on the ISP's filtering and must be tested on the target network.

System: Windows 10/11 x64. Windows ARM64 is not supported.
