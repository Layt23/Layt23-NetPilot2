# NetPilot 1.2.2

- Fixed the persistent winws2 startup failure by removing the `@config` argument-file path entirely.
- NetPilot now reads each profile line and passes it as a separate native process argument using .NET ArgumentList. This avoids winws2's shell-style wordexp parser, which was rejecting the profile on the user's Windows installation.
- CI now validates the exact same direct-argument launch mode with winws2 `--dry-run`, rather than validating a config-file path the app no longer uses.
- Retains TCP HTTP/TLS and UDP QUIC/HTTP3 profiles with the browser, Discord and Telegram process allowlist.
- Keeps explicit startup failure reporting.

## NetPilot 1.2.1

- Removed shell-incompatible comment text from the argument file and corrected CRLF-safe profile validation.
- Added startup checks to avoid a false active status.

## NetPilot 1.2.0

- Added a separate UDP 443 profile for QUIC/HTTP3 Initial packets.
- Uses zapret2's built-in `fake_default_quic` blob with two repeats.
- Applies the browser/Discord/Telegram process allowlist to TCP and QUIC profiles.

## NetPilot 1.1.1

- GUI launcher for upstream zapret2 v1.0.9 / winws2 with process-scoped TCP HTTP/TLS profile.

## NetPilot 1.1.0

- Replaced passive monitoring with a GUI launcher for zapret2 / winws2.
- Bundles upstream Windows x64 engine, Lua strategy libraries and runtime files.
