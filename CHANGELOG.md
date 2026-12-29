# NetPilot 1.2.1

- Fixed winws2 profile parsing by removing shell-incompatible comment text from the argument file.
- Corrected the QUIC profile boundary using the documented `--new` and `--name=web-quic` options.
- Kept the TCP HTTP/TLS and UDP QUIC/HTTP3 process-scoped profiles.
- Improved startup handling: NetPilot waits for winws2 initialization and reports an immediate engine exit instead of showing a false active state.

## NetPilot 1.2.0

- Added a separate UDP 443 profile for QUIC/HTTP3 Initial packets.
- Uses zapret2's built-in `fake_default_quic` blob with a conservative two-repeat baseline.
- Applied the same explicit browser/Discord/Telegram process allowlist to the QUIC profile; game and unknown processes remain outside desynchronization handling.
- Restricted WinDivert capture to TCP 80/443 and outbound UDP 443.
- Updated the interface and release documentation to show TCP + QUIC support.
- Added CI dry-run validation for the complete profile.

## NetPilot 1.1.1

- Corrects the release instructions to describe the actual DPI engine launcher.
- Keeps the bundled zapret2 v1.0.9 engine and process-scoped TCP HTTP/TLS profile.
- Documents the QUIC/HTTP3 limitation and the distinction between DPI filtering and geo/IP restrictions.

## NetPilot 1.1.0

- Replaced passive-only monitoring with a GUI launcher for upstream zapret2 / winws2.
- Bundles zapret2 v1.0.9 Windows x64 engine, Lua strategy libraries and runtime files.
- Added start/stop controls and engine log output.
- Added a conservative HTTP/TLS profile restricted to selected browser, Discord and Telegram processes.
- Game executables and unknown processes are excluded from desynchronization handling.
