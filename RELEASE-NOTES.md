# NetPilot 1.2.12

- Added dedicated TLS/TCP and QUIC/HTTP3 handling for Claude and Gemini alongside ChatGPT.
- Added the service-specific Claude CDN/API and Gemini web/API hostnames to the AI-service rules.
- Excluded AI-service domains from generic TLS and QUIC rules so the strategies do not overlap.
- Removed automatic VPN-route detection and unused in-app diagnostic controls; the three AI services now use the dedicated rules whenever the selected profile runs.
- Simplified the main window and retained both Googlevideo modes.
