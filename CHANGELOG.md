# NetPilot 1.2.4

- Reduced QUIC fake-packet repeats from 6 to 2 to lower packet overhead and test faster YouTube video startup/streaming.
- Kept the upstream HTTP and TLS strategy chains unchanged.
- Kept process allowlisting limited to browsers, Discord and Telegram; game processes remain excluded.
- Updated the application title, startup diagnostics, README and CI validation for the lower-overhead QUIC profile.

Important: this is a targeted tuning change, not a measured guarantee for every ISP. Real speed and bypass reliability must be tested on the user's network.

## NetPilot 1.2.3

- Replaced the unvalidated generic TCP strategy with the official zapret2 example chains for HTTP, TLS and QUIC.
- HTTP/80 uses `fake_default_http` + `multisplit`.
- TLS/443 uses `fake_default_tls` + `multidisorder`.
- QUIC/UDP 443 used `fake_default_quic` with six repeats.
- Retained the application allowlist for browsers, Discord and Telegram; game processes are not intentionally desynchronized.

## NetPilot 1.2.2

- Fixed winws2 startup by passing profile options directly through .NET ArgumentList instead of an @config file.

## NetPilot 1.2.1

- Corrected profile parsing and added startup checks.

## NetPilot 1.2.0

- Added a separate UDP 443 profile for QUIC/HTTP3 Initial packets.
- Used `fake_default_quic` with two repeats.

## NetPilot 1.1.1

- GUI launcher for upstream zapret2 v1.0.9 / winws2 with process-scoped TCP HTTP/TLS profile.

## NetPilot 1.1.0

- Replaced passive monitoring with a GUI launcher for zapret2 / winws2.
- Bundles upstream Windows x64 engine, Lua strategy libraries and runtime files.
