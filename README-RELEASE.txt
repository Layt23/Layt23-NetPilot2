NetPilot 1.2.11 — DPI bypass launcher for Windows x64

1. Extract the entire ZIP to a normal folder.
2. Run NetPilot.exe and approve the Windows administrator prompt.
3. Press “Включить обход”.

This release automatically detects when chatgpt.com uses the active VPNUS WireGuard route and skips only the dedicated OpenAI DPI rules for that launch. Other DPI rules and both YouTube modes remain active.

It also includes a read-only ChatGPT route check:
- Uses the Windows system resolver (including hosts) and normal routing.
- Shows the selected source IP and adapter for TCP/443, including VPNUS.
- Performs a regular HTTPS GET without forcing Cloudflare IPs or changing VPN/network settings.

The existing dedicated ChatGPT/OpenAI rules remain unchanged:
- TLS/TCP 443: chatgpt.com, openai.com, oaistatic.com, oaiusercontent.com and oaistatsig.com, including ws.chatgpt.com WebSocket handshakes.
- QUIC/UDP 443: a separate strategy for the same OpenAI domain set.
- OpenAI domains are excluded from generic TLS/QUIC rules to prevent overlapping strategies.

The existing YouTube Googlevideo Window Size and Light TLS modes are unchanged in this release.

Only the listed browser, Discord and Telegram process names are included in the desynchronization profiles. Game clients are excluded from that allowlist. WinDivert still captures selected ports at the kernel boundary before process filtering.

The package includes the upstream zapret2 v1.0.9 winws2 engine, Lua strategy libraries and required Windows runtime files.

This is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions. The targeted strategy is not guaranteed to work on every ISP or VPN route.

System: Windows 10/11 x64. Windows ARM64 is not supported.
