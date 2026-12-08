@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0new-project.ps1" %*
if errorlevel 1 (
    echo.
    pause
    exit /b 1
)