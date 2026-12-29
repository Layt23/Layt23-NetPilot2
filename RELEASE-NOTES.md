# NetPilot 1.2.18

- Added checks for hostnames already in the Windows DNS cache at startup, plus automatic checks for newly observed hostnames.
- Added separate DNS, TCP, TLS and HTTP diagnostics so failures are attributed to the stage where they occur.
- Added manual URL/domain testing and a persistent local log with timestamps.
- Kept the existing DPI profiles, YouTube modes and WinDivert shutdown controls unchanged.
