# NetPilot 1.2.24

- Added system DNS-over-HTTPS activation to the main bypass button, using Cloudflare and Google resolvers with plaintext UDP fallback disabled.
- Added backup and restoration of DNS server addresses for active physical adapters on normal stop, app close, and unexpected engine exit.
- Added a preflight DNS resolution check; if DoH cannot be configured or verified, DNS changes are rolled back and winws2 is not started.
- Retained and documented system-wide UDP/443 QUIC/HTTP/3 desynchronization for AI services and general web domains in both profiles.
- Existing YouTube modes, AI domain rules, split-routing option and WinDivert emergency shutdown remain unchanged.

DNS-over-HTTPS is a resolver transport change, not a VPN. QUIC rules cover UDP/443; this does not guarantee access where the ISP blocks resolver IPs, all UDP, or the destination IP itself.
