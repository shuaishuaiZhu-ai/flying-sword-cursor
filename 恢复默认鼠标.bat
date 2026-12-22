@echo off
chcp 65001 >nul
cd /d "%~dp0"
taskkill /F /IM FlyingSwordTrail.exe >nul 2>&1
powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0restore_cursor.ps1"
echo 已恢复为您原来的 Windows 默认鼠标！
timeout /t 2 >nul
