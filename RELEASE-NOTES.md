# NetPilot 1.2.8

- Added dedicated TCP/TLS desynchronization for ChatGPT/OpenAI domains, including the `ws.chatgpt.com` WebSocket endpoint over TCP 443.
- Added a dedicated QUIC/HTTP3 strategy for ChatGPT/OpenAI domains.
- Excluded OpenAI domains from generic TLS/QUIC rules to avoid overlapping strategies.
- Preserved both existing Googlevideo modes without changes.

This is a targeted network strategy and still requires testing on the target ISP/VPN route. It does not bypass geographic, IP-based or account restrictions.
