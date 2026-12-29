# NetPilot 1.2.13

- Added a “Полностью закрыть” button to stop the winws2 engine and its child processes, verify shutdown, release WinDivert handles, and close NetPilot.
- NetPilot remains open if the engine cannot be stopped, so a failed shutdown is visible.
- Avoided forcibly stopping a WinDivert driver that may be shared with another application.
