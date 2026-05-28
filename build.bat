@echo off
echo [*] Checking for PyInstaller...
pip show pyinstaller >nul 2>&1
if %errorLevel% neq 0 (
    echo [*] Installing PyInstaller...
    pip install pyinstaller
)

echo [*] Building Unblocker.exe ...
pyinstaller --onefile --noconsole --name Unblocker unblocker_app.py

echo.
echo [*] Done! Your exe is in the dist\ folder.
pause
