@echo off
chcp 65001 >nul
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0apply_cursor.ps1"
start "" "%~dp0FlyingSwordTrail.exe"
