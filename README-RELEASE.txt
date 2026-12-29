NetPilot 1.2.27 — ChatGPT + Claude + Gemini + Discord + YouTube (Windows x64)

1. Extract the entire ZIP to a normal folder.
2. Run NetPilot.exe and approve the Windows administrator prompt.
3. Press “Включить обход”.

“Полностью закрыть” stops the NetPilot engine and unloads the WinDivert driver when no other process is using it.

“ЭКСТРЕННО выгрузить WinDivert” is system-wide: after confirmation it terminates every winws.exe and winws2.exe process, discovers driver services whose registered image is WinDivert64.sys, stops them, and verifies their stopped state. Other zapret instances will also be stopped. If another unrelated application still holds a WinDivert handle, Windows can refuse to unload the driver; no user-mode app can safely force-unload a kernel driver while it is in use.

The selected profile applies dedicated TCP/TLS and QUIC/HTTP3 rules only to the listed ChatGPT, Claude, Gemini and Discord domains. The broad catch-all HTTP/TLS/QUIC rules have been removed. The two YouTube modes remain available: Window Size (default) and Light TLS.

Unrelated sites and game traffic are not routed through a tunnel or desynchronized by these rules. DNS settings and Windows routes are not changed. WinDivert still observes the configured outbound TCP/UDP 443 filter, but unrelated packets are passed through unchanged.

Important limitations:
- Discord voice media commonly uses UDP ports outside 443; this app does not tunnel those packets.
- This is a DPI circumvention tool, not a VPN. It cannot change your public IP or remove geo/IP/account restrictions.
- IP-based blocking, ECH, or UDP voice filtering may require a real external VPN/tunnel and cannot be fixed by this no-server profile.

System: Windows 10/11 x64. Windows ARM64 is not supported.
