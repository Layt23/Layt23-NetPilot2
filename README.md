# NetPilot

NetPilot 1.2.6 adds two selectable Googlevideo modes. Choose one in the GUI before starting the engine.

NetPilot is a Windows GUI wrapper around the upstream **zapret2 / winws2** DPI engine.

## Profiles (1.2.6)

- **Window Size (default):** uses the dedicated `googlevideo.com` `wssize_fixer` + `multidisorder` strategy and captures empty TCP ACKs. This is the current mode that improved playback, but may add system-wide capture overhead on TCP 80/443.
- **Light TLS:** uses the dedicated Googlevideo TLS `multidisorder` strategy without `wssize_fixer` and without empty TCP ACK capture. It may reduce overhead, but can be less effective on networks that require receive-window correction.
- Select the mode before starting. Both modes retain the process allowlist and QUIC handling.

## Profile details (Window Size mode)

- HTTP over TCP/80: upstream `fake_default_http` + `multisplit`.
- YouTube video CDN over TCP/443: a dedicated `googlevideo.com` profile using upstream `wssize_fixer` and `multidisorder`. The general TLS profile explicitly excludes `googlevideo.com` to avoid applying two strategies to the same connection.
- General TLS over TCP/443: upstream `fake_default_tls` + `multidisorder`, excluding the YouTube video CDN.
- QUIC over UDP/443: upstream `fake_default_quic` with two repeats.
- Process filtering is limited to browsers, Discord and Telegram. Game clients are not in the application allowlist.
- WinDivert capture is restricted to TCP 80/443 and outbound UDP 443. `--wf-tcp-empty=1` is enabled because `wssize_fixer` must observe the full TCP flow to restore the receive window after the initial desynchronization phase.

## Performance and compatibility notes

The full-flow empty-ACK capture can increase CPU usage, potentially substantially on Windows. The process allowlist prevents game processes from being desynchronized, but matching TCP packets are still captured by WinDivert before the application filter is applied. This profile is intentionally limited to browser/Discord/Telegram flows at the engine level, but capture overhead is system-wide on TCP 80/443. If CPU load becomes excessive, stop NetPilot and use a build without the Googlevideo Window Size strategy.

The YouTube strategy is based on the documented zapret2 `wssize_fixer` mechanism. It is not a guaranteed fix for every ISP; provider-specific DPI behavior still requires live testing.

## Important limitations

- These are baseline strategies, not ISP-specific auto-detection.
- Some services may use QUIC on non-standard ports or other UDP protocols; those are not covered.
- NetPilot is not a VPN and cannot remove geo/IP/account restrictions.

## Upstream

The engine and Lua libraries are from https://github.com/bol-van/zapret2 (MIT). WinDivert components are distributed by the upstream project under their own license. See upstream LICENSE and release notes in the bundled engine directory.
