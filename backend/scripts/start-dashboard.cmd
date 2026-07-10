@echo off
setlocal
set "ROOT=%~dp0..\.."
set "PATH=%ROOT%\tools\node-v20.19.0-win-x64;%PATH%"
if exist "%ProgramFiles%\nodejs\node.exe" set "PATH=%ProgramFiles%\nodejs;%PATH%"
cd /d "%ROOT%\windflow-vision-main"

if not exist "dist\client" (
  if not exist "dist\server" (
    echo [%date% %time%] ERROR: dashboard build missing.>> ..\backend\logs\dashboard-startup.log
    exit /b 1
  )
)

echo [%date% %time%] Starting WindOps dashboard preview on port 4173>> ..\backend\logs\dashboard-startup.log
node node_modules\vite\bin\vite.js preview --host 0.0.0.0 --port 4173
