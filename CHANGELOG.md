# NetPilot 1.1.1

- Corrects the release instructions to describe the actual DPI engine launcher.
- Keeps the bundled zapret2 v1.0.9 engine and process-scoped TCP HTTP/TLS profile.
- Adds an explicit CI dry-run validation of the profile before packaging.
- Documents the current QUIC/HTTP3 limitation and the distinction between DPI filtering and geo/IP restrictions.

## NetPilot 1.1.0

- Replaced passive-only monitoring with a GUI launcher for upstream zapret2 / winws2.
- Bundles zapret2 v1.0.9 Windows x64 engine, Lua strategy libraries and runtime files.
- Added start/stop controls and engine log output.
- Added a conservative HTTP/TLS profile restricted to selected browser, Discord and Telegram processes.
- Game executables and unknown processes are excluded from desynchronization handling.
