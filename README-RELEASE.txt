NetPilot 1.2.15 — ChatGPT + Claude + Gemini + YouTube (Windows x64)

1. Extract the entire ZIP to a normal folder.
2. Run NetPilot.exe and approve the Windows administrator prompt.
3. Press “Включить обход”.

“Полностью закрыть” stops the NetPilot engine and unloads the WinDivert driver when no other process is using it.

“ЭКСТРЕННО выгрузить WinDivert” is system-wide: after confirmation it terminates every winws.exe and winws2.exe process, discovers driver services whose registered image is WinDivert64.sys, stops them, and verifies their stopped state. Other zapret instances will also be stopped. If another unrelated application still holds a WinDivert handle, Windows can refuse to unload the driver; no user-mode app can safely force-unload a kernel driver while it is in use.

The selected profile applies dedicated TCP/TLS and QUIC/HTTP3 rules to ChatGPT, Claude and Gemini. AI domains are excluded from generic TLS/QUIC rules to avoid overlapping strategies.

The two YouTube modes remain available:
- Window Size (default)
- Light TLS

Only Chrome, Edge, Firefox, Brave, Opera, Opera GX, Vivaldi, Discord and Telegram are included in the application allowlist. Game clients are excluded.

This is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions. Results depend on the ISP, VPN route and filtering method.

System: Windows 10/11 x64. Windows ARM64 is not supported.
