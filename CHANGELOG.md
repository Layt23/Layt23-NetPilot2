# NetPilot 1.2.3

- Replaced the unvalidated generic TCP strategy with the official zapret2 example chains for HTTP, TLS and QUIC.
- HTTP/80 now uses the upstream `fake_default_http` + `multisplit` chain.
- TLS/443 now uses the upstream `fake_default_tls` + `multidisorder` chain.
- QUIC/UDP 443 now uses the upstream `fake_default_quic` with six repeats.
- Split HTTP and TLS into separate profiles so payload detection and desynchronization chains match the protocol being handled.
- Retained the application allowlist: browsers, Discord and Telegram only; game processes are not intentionally desynchronized.
- Updated release documentation and CI validation to check all three protocol profiles.

Important: these are upstream baseline strategies, not a guarantee for every ISP. NetPilot does not claim that bypass is successful until the target services are tested on the user's network.

## NetPilot 1.2.2

- Fixed the persistent winws2 startup failure by removing the `@config` argument-file path entirely.
- NetPilot now reads each profile line and passes it as a separate native process argument using .NET ArgumentList.
- CI validates the direct-argument launch mode with winws2 `--dry-run`.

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
