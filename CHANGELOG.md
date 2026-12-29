# NetPilot 1.1.0

This release changes NetPilot from a passive packet monitor into a GUI launcher for the upstream zapret2 / winws2 DPI engine.

- Bundles upstream zapret2 v1.0.9 Windows x64 engine, Lua strategy libraries and required runtime files.
- Adds a real start/stop control for winws2.
- Adds a conservative HTTP/TLS profile limited to explicitly listed browser, Discord and Telegram processes.
- Game executables and unknown processes are excluded from the desynchronization profile.
- Keeps a visible engine log and stops the child process tree on exit.
- Clearly documents that QUIC/HTTP3 and geo/IP restrictions are not covered by this initial profile.

This is an initial engine integration, not a guarantee of successful bypass on every ISP or game.
