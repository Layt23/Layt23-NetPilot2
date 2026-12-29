# NetPilot

NetPilot is a Windows GUI wrapper around the upstream **zapret2 / winws2** DPI engine.

## Current profile

- TCP HTTP/TLS desynchronization for selected browser, Discord and Telegram processes.
- UDP QUIC/HTTP3 handling for selected processes, limited to QUIC Initial packets on UDP 443.
- Process filtering is applied to both TCP and UDP profiles. Game clients and unknown processes are not in the application allowlist and therefore do not receive desynchronization handling.
- WinDivert capture is restricted to TCP 80/443 and outbound UDP 443.
- Start/stop controls and engine output log.

The QUIC strategy uses zapret2's built-in `fake_default_quic` blob with two repeats. It is a conservative baseline, not a universal ISP-specific strategy.

## NetPilot 1.2.1 fix

The winws2 argument file is intentionally kept free of comment lines. winws2 parses `@config` files using shell-style word expansion; comment text containing shell metacharacters can make the parser reject the entire profile. The QUIC profile is separated using the documented `--new` option. Startup state now checks that winws2 remains alive after initialization.

## Important limitations

- WinDivert still captures matching port traffic at the kernel boundary before winws2 applies the process filter. UDP 443 capture is outbound only; unrelated traffic is not intentionally modified.
- Some services may use QUIC on non-standard ports or other UDP protocols; those are not covered.
- No automatic strategy selection or ISP detection is included yet.
- A single strategy cannot be guaranteed to work on every ISP. Verify target websites and games on the actual network.
- This is not a VPN and cannot bypass geo/IP/account restrictions.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.

Build validation is required to pass before the 1.2.1 release artifact is considered ready.
