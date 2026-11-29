@echo off
echo ========================================
echo  ZKTeco Scanner Bridge - Starting...
echo ========================================
echo.
echo This server allows your web app to communicate with the fingerprint scanner.
echo Keep this window OPEN while using the web application!
echo.
echo Press Ctrl+C to stop the server.
echo.
echo ========================================

cd /d "%~dp0ScannerBridge\bin\Debug"
if exist ScannerBridge.exe (
    echo Starting ScannerBridge.exe...
    echo.
    ScannerBridge.exe
) else (
    echo ERROR: ScannerBridge.exe not found!
    echo.
    echo Please build the ScannerBridge project first:
    echo 1. Open Visual Studio
    echo 2. Add ScannerBridge.csproj to solution
    echo 3. Right-click ScannerBridge project -^> Build
    echo.
    pause
)
