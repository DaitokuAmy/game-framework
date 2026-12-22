@echo off
setlocal
if "%~1"=="" goto usage
if not "%~2"=="" goto usage
if not exist "%~f1\tools\deploy.cmd" goto usage
"%~f1\tools\deploy.cmd" "%~dp0.."

:usage
echo Usage: %~nx0 ^<toolkit-path^> 1>&2
exit /b 2
