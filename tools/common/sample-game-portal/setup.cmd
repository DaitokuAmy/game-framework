@echo off
setlocal
cd /d "%~dp0"
call npm ci --no-fund --no-audit
if errorlevel 1 exit /b 1
python -c "import PIL" 2>nul || echo Install Pillow for TGA previews: python -m pip install Pillow
call npm run build
