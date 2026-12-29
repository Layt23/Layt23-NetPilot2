# NetPilot 1.2.11

- Added complete VPNUS-aware ChatGPT handling: if Windows routes chatgpt.com through the active VPNUS WireGuard adapter, the app skips only the dedicated OpenAI TCP/TLS and QUIC DPI sections for that launch.
- Added the in-app **Проверить ChatGPT + VPN** diagnostic, which reports the selected adapter/source IP and performs a normal HTTPS GET using Windows DNS/hosts and routing.
- No Cloudflare IP is forced, and no VPN, DNS, hosts, route or proxy settings are changed.
- Preserved all Googlevideo and remaining DPI rules.
