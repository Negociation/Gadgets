@echo off
setlocal
chcp 65001 >nul
if not exist "%~dp0setup.ps1" (
    echo Extraia o kit inteiro para uma pasta e rode uninstall.cmd de la.
    pause
    exit /b 1
)
set "NGSELF=%~f0"
fltmc >nul 2>&1
if errorlevel 1 (
    echo Precisa de administrador: aceite a janela que vai abrir.
    powershell -NoProfile -Command "Start-Process -FilePath $env:NGSELF -Verb RunAs"
    exit /b
)
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0setup.ps1" -Uninstall
echo.
pause
