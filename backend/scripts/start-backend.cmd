@echo off
setlocal
set "ROOT=%~dp0..\.."
set "PATH=%ROOT%\tools\node-v20.19.0-win-x64;%PATH%"
if exist "%ProgramFiles%\nodejs\node.exe" set "PATH=%ProgramFiles%\nodejs;%PATH%"
cd /d "%ROOT%\backend"

if not exist "dist\index.js" (
  echo [%date% %time%] ERROR: dist\index.js missing. Run npm run build first.>> logs\backend-startup.log
  exit /b 1
)

echo [%date% %time%] Starting WindOps backend>> logs\backend-startup.log
node dist\index.js >> logs\backend.out.log 2>> logs\backend.err.log
