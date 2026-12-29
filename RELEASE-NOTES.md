# NetPilot 1.2.25

- Replaced direct Windows public-DNS configuration with a bundled local DNS proxy based on the official AdGuard dnsproxy 0.87.1 release.
- The main bypass button starts the proxy on IPv4 and IPv6 loopback, uses Cloudflare and Google DNS-over-HTTPS upstreams with bootstrap addresses, and enables DNS caching.
- NetPilot verifies both local DNS listeners before changing adapter settings, then verifies system DNS resolution. If any check fails, it restores the saved DNS configuration and stops the proxy.
- Original DNS settings are backed up per active physical adapter and restored when the bypass is stopped or the app closes. A stale backup is recovered before a new activation.
- The release ZIP includes and validates dnsproxy.exe alongside NetPilot.exe and winws2.exe.

This changes DNS transport only. It does not create a VPN or guarantee access if the ISP blocks the destination IP addresses or the DoH upstream connections themselves.
