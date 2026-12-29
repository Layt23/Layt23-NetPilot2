# NetPilot 1.2.26

- Removed Cloudflare WARP integration, SOCKS5 settings, and PAC-based split routing.
- Removed the bundled local DNS-over-HTTPS proxy and all automatic DNS server changes.
- Added startup recovery for DNS and Windows proxy settings left by earlier NetPilot versions. Recovery preserves settings that the user or another application has already changed.
- Restored the simple zapret2 / winws2 application flow with the existing TLS and QUIC profiles. No WARP, VPN, external proxy, or forced DNS is used.
