NetPilot 1.2.18 — ChatGPT + Claude + Gemini + YouTube (Windows x64)

1. Extract the entire ZIP to a normal folder.
2. Run NetPilot.exe and approve the Windows administrator prompt.
3. Press “Включить обход”.

“Полностью закрыть” stops the NetPilot engine and unloads the WinDivert driver when no other process is using it.

“ЭКСТРЕННО выгрузить WinDivert” is system-wide: after confirmation it terminates every winws.exe and winws2.exe process, discovers driver services whose registered image is WinDivert64.sys, stops them, and verifies their stopped state. Other zapret instances will also be stopped. If another unrelated application still holds a WinDivert handle, Windows can refuse to unload the driver; no user-mode app can safely force-unload a kernel driver while it is in use.

The selected profile applies dedicated TCP/TLS and QUIC/HTTP3 rules to ChatGPT, Claude and Gemini, including authentication, API, WebSocket and Cloudflare challenge domains. Process allowlisting has been removed: the rules now cover system-wide outbound TCP/UDP 443 traffic, regardless of which browser or application is used. AI domains are excluded from generic TLS/QUIC rules to avoid overlapping strategies. The hostname cache option was removed because these strategies inspect TLS ClientHello directly.

The two YouTube modes remain available:
- Window Size (default)
- Light TLS

The DPI rules apply system-wide to matching traffic, including browsers and desktop applications.

This is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions. Results depend on the ISP, VPN route and filtering method.

System: Windows 10/11 x64. Windows ARM64 is not supported.


Site diagnostics:
- Existing cached hostnames are checked at startup; newly appearing hostnames are checked automatically afterward.
- DNS, TCP, TLS and HTTP stages are logged separately with error details.
- Enter a URL/domain and press “Проверить сайт” for an immediate check.
- “Открыть лог диагностики” opens %LOCALAPPDATA%\\NetPilot\\diagnostics.log.
- This does not inspect browser console/JavaScript errors and may not see hostnames resolved only through browser DoH. Logs remain local.
