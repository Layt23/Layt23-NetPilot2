NetPilot 1.2.14 — ChatGPT + Claude + Gemini + YouTube (Windows x64)

1. Extract the entire ZIP to a normal folder.
2. Run NetPilot.exe and approve the Windows administrator prompt.
3. Press “Включить обход”.

Use “Полностью закрыть” to stop the NetPilot winws2 engine and its child processes, wait for the engine to exit, release its WinDivert handles, explicitly stop the WinDivert 2.2 driver service, verify that it is stopped, and then close the application. If Windows cannot unload the driver because another process still uses it, NetPilot stays open and reports the failure.

The Windows WinDivert driver is released when the last handle is closed. NetPilot does not forcibly stop a WinDivert driver instance that may be shared by another application.

The selected profile applies dedicated TCP/TLS and QUIC/HTTP3 rules to ChatGPT, Claude and Gemini. AI domains are excluded from generic TLS/QUIC rules to avoid overlapping strategies.

The two YouTube modes remain available:
- Window Size (default)
- Light TLS

Only Chrome, Edge, Firefox, Brave, Opera, Opera GX, Vivaldi, Discord and Telegram are included in the application allowlist. Game clients are excluded.

This is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions. Results depend on the ISP, VPN route and filtering method.

System: Windows 10/11 x64. Windows ARM64 is not supported.
