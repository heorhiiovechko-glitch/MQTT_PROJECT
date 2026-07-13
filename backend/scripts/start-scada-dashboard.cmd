@echo off
setlocal
set "PHP=C:\WindOps\tools\php\php.exe"
set "ROOT=D:\Scada"
set "PORT=8080"
set "LOG=%~dp0..\logs\scada-dashboard-startup.log"

if not exist "%PHP%" (
  echo [%date% %time%] ERROR: PHP not found at %PHP%>> "%LOG%"
  exit /b 1
)

for /f "tokens=5" %%P in ('netstat -ano ^| findstr ":%PORT% .*LISTENING"') do (
  taskkill /PID %%P /F >nul 2>&1
)

echo [%date% %time%] Starting SCADA dashboard on 0.0.0.0:%PORT% root=%ROOT%>> "%LOG%"
start "" /B "%PHP%" -S 0.0.0.0:%PORT% -t "%ROOT%"
exit /b 0
