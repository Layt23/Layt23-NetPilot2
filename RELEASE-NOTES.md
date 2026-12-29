# NetPilot 1.2.16

- Removed process allowlisting from both profiles. Matching DPI rules now apply system-wide, including browsers and desktop applications.
- Expanded ChatGPT coverage with authentication, WebSocket, Cloudflare challenge, and supporting service domains from OpenAI's current network guidance.
- Added the Anthropic API hostname to the Claude TLS/QUIC rules.
- Removed the hostname cache option; the selected strategies inspect TLS ClientHello directly.
- Preserved both Googlevideo modes: Window Size and Light TLS.
- Updated profile validation to reject process filters and verify the expanded AI domain list.
