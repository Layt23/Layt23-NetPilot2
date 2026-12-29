@echo off
setlocal
cd /d "%~dp0"
dotnet publish NetPilot.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o "dist\NetPilot-win-x64"
if errorlevel 1 pause & exit /b 1
echo Build complete: dist\NetPilot-win-x64\NetPilot.exe
pause
