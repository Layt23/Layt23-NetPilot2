# NetPilot 1.2.15

- Added “ЭКСТРЕННО выгрузить WinDivert” for system-wide emergency cleanup.
- Finds the real WinDivert driver service from the registered WinDivert64.sys path (the common service name is WinDivert), instead of relying on the incorrect WinDivert2.2 guess.
- Stops all detected WinDivert driver services and verifies that Windows reports them as STOPPED.
- Terminates all winws.exe and winws2.exe instances before requesting driver unload.
- If another application still holds a WinDivert handle, Windows may refuse to unload the kernel driver; NetPilot reports that instead of claiming success.
