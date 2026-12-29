# NetPilot 1.2.27

- Added dedicated Discord TLS and QUIC/HTTP3 desynchronization rules for Discord service domains.
- Removed catch-all HTTP, TLS and QUIC desynchronization chains; only selected ChatGPT, Claude, Gemini, Discord and YouTube video domains are processed.
- Kept DNS settings and Windows routes unchanged; unrelated traffic is not routed through a tunnel or desynchronized.
- Documented limitations: Discord voice UDP outside port 443 and IP/geo blocking are not handled by this no-server DPI profile.
