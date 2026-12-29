# NetPilot 1.2.15

- Added an explicit emergency WinDivert unload action.
- Detects the actual Windows driver service by its WinDivert64.sys image path instead of assuming a version-specific service name.
- Emergency mode terminates all running winws.exe and winws2.exe processes, stops each discovered WinDivert driver service, and verifies the stopped state.
- Fixed locale-independent parsing of the Windows service state.
