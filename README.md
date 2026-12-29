# NetPilot 1.0.0

Portable Windows 10/11 x64 TCP/UDP connection diagnostics for investigating game connection failures.

## Download

The ready-to-run portable package is published under **Releases** as `NetPilot-1.0.0-win-x64.zip`. Extract the ZIP and launch `NetPilot.exe`. No .NET installation is required. Windows will request administrator approval because WinDivert requires elevation.

## What it does

- Passively observes IPv4/IPv6 TCP and UDP traffic.
- Shows per-process TCP/UDP activity (where Windows flow events provide attribution).
- Highlights TCP SYNs without an observed SYN-ACK and UDP flows without observed inbound packets.
- Exports a text diagnostic report.

## Safety and limitations

This is a passive diagnostic release, **not a DPI bypass**. It does not modify, block, redirect, or inject packets. Missing responses in a local capture do not prove packet loss or DPI filtering. The bundled WinDivert 2.2.2-A component is an official third-party signed driver; some security products may flag packet-divert drivers. Do not disable antivirus or add exclusions just to run it.

Source license: MIT. WinDivert is distributed under LGPL-3.0-or-later; its corresponding upstream source archive and notices are included in the release ZIP.
