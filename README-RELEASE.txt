NetPilot 1.2.23 — ChatGPT + Claude + Gemini + YouTube (Windows x64)

1. Extract the entire ZIP to a normal folder.
2. Run NetPilot.exe and approve the Windows administrator prompt.
3. Press “Включить обход”.

“Полностью закрыть” stops the NetPilot engine and unloads the WinDivert driver when no other process is using it.

“ЭКСТРЕННО выгрузить WinDivert” is system-wide: after confirmation it terminates every winws.exe and winws2.exe process, discovers driver services whose registered image is WinDivert64.sys, stops them, and verifies their stopped state. Other zapret instances will also be stopped. If another unrelated application still holds a WinDivert handle, Windows can refuse to unload the driver; no user-mode app can safely force-unload a kernel driver while it is in use.

The selected profile applies dedicated TCP/TLS and QUIC/HTTP3 rules to ChatGPT, Claude and Gemini, including authentication, API, WebSocket, CDN, WorkOS and Cloudflare challenge domains. Process allowlisting has been removed: the rules now cover system-wide outbound TCP/UDP 443 traffic, regardless of which browser or application is used. AI domains are excluded from generic TLS/QUIC rules to avoid overlapping strategies. The hostname cache option was removed because these strategies inspect TLS ClientHello directly.

The two YouTube modes remain available:
- Window Size (default)
- Light TLS

The DPI rules apply system-wide to matching traffic, including browsers and desktop applications.

This is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions. Results depend on the ISP, VPN route and filtering method.

System: Windows 10/11 x64. Windows ARM64 is not supported.


AI-only split routing:
- Configure Cloudflare WARP desktop: Preferences > Advanced > Configure Proxy > enable local proxy > SOCKS5 > port 40000.
- Select WARP via Local Proxy and connect.
- In NetPilot, select "Маршрутизация GPT + Claude". Only OpenAI/ChatGPT and Claude/Anthropic domains use the local proxy; all other domains go DIRECT.
- NetPilot checks the SOCKS5 handshake and ChatGPT TCP/443 before applying the PAC file, and restores previous Windows proxy settings when disabled or closed.
- This is not a standalone VPN and does not change consumer WARP's exit country.


CLOUDFLARE WARP
NetPilot includes the official Cloudflare WARP MSI installer in the warp folder. NetPilot runs it through Windows Installer.
Click "Обход GPT + Claude" to install WARP if needed, start the client,
connect the WARP tunnel, and verify the live connection.
WARP routes all device internet traffic, not only ChatGPT and Claude.
Use "Отключить WARP" to disconnect it. The WARP service remains installed.
