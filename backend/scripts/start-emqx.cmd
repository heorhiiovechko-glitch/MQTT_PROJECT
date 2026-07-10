@echo off
setlocal
set "ROOT=%~dp0..\.."
set "EMQX_HOME=%ROOT%\tools\emqx"
if exist "C:\WindOps\tools\emqx\bin\emqx.cmd" set "EMQX_HOME=C:\WindOps\tools\emqx"
cd /d "%EMQX_HOME%"

if not exist "bin\emqx.cmd" (
  echo [%date% %time%] ERROR: EMQX not found at %EMQX_HOME%>> "%ROOT%\backend\logs\emqx-startup.log"
  exit /b 1
)

call bin\emqx.cmd ping >nul 2>&1
if not errorlevel 1 (
  echo [%date% %time%] EMQX already running>> "%ROOT%\backend\logs\emqx-startup.log"
  exit /b 0
)

echo [%date% %time%] Starting EMQX>> "%ROOT%\backend\logs\emqx-startup.log"
call bin\emqx.cmd start
exit /b %ERRORLEVEL%
