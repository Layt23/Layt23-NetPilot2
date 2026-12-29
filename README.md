# NetPilot

NetPilot is a Windows GUI wrapper around the upstream **zapret2 / winws2** DPI engine.

## Scope of this build

- Launches the upstream packet engine with a bundled, explicit profile.
- The initial profile processes HTTP/TLS only for selected browser, Discord and Telegram process names.
- Other processes, including game clients, are excluded by the profile filter and pass through untouched.
- Stop terminates the engine process tree.
- This is not a VPN and cannot bypass geo/IP/account restrictions.

## Important limitations

The current profile is a conservative TCP HTTP/TLS baseline. QUIC/HTTP3 (UDP 443) is not enabled in this first integration, so some browsers may need QUIC disabled or may fall back to TCP. Game traffic is not intentionally modified. However, the WinDivert filter still intercepts TCP 80/443 at the kernel boundary; process attribution depends on winws2's connection tracking and Windows endpoint lookup.

No claim is made that one strategy works on every ISP. The user must verify target services and games on their own network.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.
