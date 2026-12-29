# NetPilot 1.2.20

- Removed automatic DNS monitoring, manual site checks and the persistent diagnostics log.
- Expanded ChatGPT host coverage using OpenAI's current network recommendations, including WebSocket, authentication, CDN, WorkOS, uploads and supporting services.
- Kept dedicated ChatGPT TLS/QUIC rules separate from generic web rules.
- Preserved the Claude/Gemini rules, both YouTube modes and WinDivert shutdown controls.

This is a DPI circumvention tool, not a VPN. It cannot remove geo/IP/account restrictions or guarantee access when the destination IP itself is blocked or DNS is redirected.
