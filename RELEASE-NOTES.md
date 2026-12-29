# NetPilot 1.2.10

- Added route-aware ChatGPT handling: when Windows routes chatgpt.com through the active VPNUS WireGuard adapter, the app skips only the dedicated OpenAI TCP/TLS and QUIC desynchronization sections for that launch.
- If VPNUS is not the selected route or route detection fails, the existing OpenAI DPI rules stay enabled.
- Preserved Googlevideo Window Size and Light TLS strategies and all other DPI rules.
- Retained the read-only ChatGPT route diagnostic from 1.2.9.

No VPN, DNS, hosts, route or proxy settings are changed.
