## NetPilot 1.2.23

- Fixed Cloudflare WARP installation: the official download is an MSI package, not an EXE.
- Bundled the installer as `warp/WarpInstaller.msi` and launch it through Windows Installer (`msiexec`) with administrator elevation.
- Added CI checks for the MSI file signature/header and Cloudflare publisher signature before packaging.
- Kept the one-button WARP connect/disconnect and live tunnel verification.
- Existing zapret2 profiles and WinDivert emergency shutdown behavior remain unchanged.

WARP remains a full-device tunnel. NetPilot controls Cloudflare's separately installed Windows client and service.
