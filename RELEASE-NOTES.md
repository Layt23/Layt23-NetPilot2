# NetPilot 1.2.9

- Added a read-only ChatGPT route diagnostic using the Windows system resolver and hosts file.
- Shows the selected local source IP and network adapter for TCP/443, including VPNUS WireGuard status.
- Checks chatgpt.com with a normal HTTPS GET; does not force Cloudflare IPs or alter VPN, DNS, hosts, routes, proxy settings or DPI rules.
- Preserved the existing ChatGPT/OpenAI and Googlevideo DPI profiles without changes.
