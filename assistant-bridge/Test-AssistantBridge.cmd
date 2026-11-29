@echo off
setlocal
"%~dp0RGRV101DC.AssistantBridge.SmokeTest.exe" "%~dp0RGRV101DC.AssistantBridge.exe"
echo.
if errorlevel 1 (
  echo Assistant Bridge test FAILED.
) else (
  echo Assistant Bridge test PASSED.
)
pause
