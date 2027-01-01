@echo off
setlocal
cd /d "%~dp0"
if not exist node_modules\.bin\vite.cmd (
    call setup.cmd
) else (
    call npm run build
)
if errorlevel 1 goto failed
node server/index.ts --open
if not errorlevel 1 exit /b
:failed
pause
exit /b 1
