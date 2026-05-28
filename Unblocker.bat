@echo off
:: Automatically request UAC Administrator permissions
net session >nul 2>&1
if %errorLevel% neq 0 (
    echo Requesting administrator privileges...
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

:: The commands run instantly after you click "Yes" on the popup
sc config WpcMonSvc start= disabled
net stop WpcMonSvc
taskkill /f /im WpcMon.exe
exit
