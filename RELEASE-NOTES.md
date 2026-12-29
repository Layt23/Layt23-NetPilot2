# NetPilot 1.2.14

- Fixed “Полностью закрыть”: after stopping winws2, NetPilot explicitly requests stop of the WinDivert 2.2 kernel service and verifies that it reaches STOPPED.
- If another process still has WinDivert open, NetPilot reports that the driver cannot yet be unloaded instead of silently claiming full cleanup.
