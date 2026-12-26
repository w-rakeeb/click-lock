@echo off
setlocal
if not exist "%~dp0ClickLock.exe" (
    echo Click Lock is missing. Run Build.ps1 in this folder to rebuild it.
    pause
    exit /b 2
)
start "" /d "%~dp0" "%~dp0ClickLock.exe" %*
if errorlevel 1 (
    echo Click Lock could not start.
    pause
    exit /b 1
)
endlocal
