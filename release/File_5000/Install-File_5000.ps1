<#
  File_5000 - ChennaiSCADA PHP web dashboard (port 5000)
  Includes portable PHP runtime + SCADA PHP application.
  Run elevated (Administrator).
#>
[CmdletBinding()]
param(
    [string]$PayloadDir   = (Join-Path $PSScriptRoot "payload"),
    [string]$PhpRoot      = "C:\Program Files\ChennaiSCADA\php",
    [string]$ScadaRoot    = "C:\Program Files\ChennaiSCADA\scada",
    [int]   $Port         = 5000,
    [string]$SqlServer    = "localhost",
    [string]$SqlPort      = "3306",
    [string]$SqlUser      = "chennai_scada_app",
    [string]$SqlPass      = "ChennaiSCADA_App_2026",
    [string]$SqlMasterDb  = "va_master",
    [string]$TaskName     = "ChennaiSCADA-Dashboard-5000",
    [switch]$Start
)
$ErrorActionPreference = "Stop"

if (-not (Test-Path $PayloadDir)) { throw "Payload not found: $PayloadDir" }
$phpSrc   = Join-Path $PayloadDir "php"
$scadaSrc = Join-Path $PayloadDir "scada"
if (-not (Test-Path $phpSrc))   { throw "PHP payload missing: $phpSrc" }
if (-not (Test-Path $scadaSrc)) { throw "SCADA payload missing: $scadaSrc" }

Write-Host "=== File_5000 install (PHP dashboard port $Port) ===" -ForegroundColor Cyan

New-Item -ItemType Directory -Force -Path $PhpRoot | Out-Null
New-Item -ItemType Directory -Force -Path $ScadaRoot | Out-Null
Copy-Item (Join-Path $phpSrc "*") $PhpRoot -Recurse -Force
Copy-Item (Join-Path $scadaSrc "*") $ScadaRoot -Recurse -Force
Write-Host "Copied PHP -> $PhpRoot" -ForegroundColor Green
Write-Host "Copied SCADA -> $ScadaRoot" -ForegroundColor Green

$configPath = Join-Path $ScadaRoot "Lib\config.php"
if (-not (Test-Path $configPath)) { throw "Missing $configPath" }
$config = @"
<?
	`$DATABASE_TYPE="MYSQL";
	`$DATABASE_SERVER="$SqlServer";
	`$DATABASE_PORT="$SqlPort";
	`$MASTER_DATABASE_NAME="$SqlMasterDb";
	`$DATABASE_USERNAME="$SqlUser";
	`$DATABASE_PASSWORD="$SqlPass";	

	include_once("functions.php");
?>
"@
Set-Content -Path $configPath -Value $config -Encoding UTF8
Write-Host "Updated MySQL settings in Lib\config.php" -ForegroundColor Green

foreach ($logDir in @(
    "C:\inetpub\wwwroot\versatile_log\EventLog",
    "C:\inetpub\wwwroot\versatile_log_8881\ErrorLog"
)) {
    New-Item -ItemType Directory -Force -Path $logDir | Out-Null
}

$logsDir = Join-Path $PSScriptRoot "logs"
New-Item -ItemType Directory -Force -Path $logsDir | Out-Null
$startCmd = Join-Path $PSScriptRoot "start-scada-dashboard.cmd"
@(
"@echo off",
"setlocal",
"set `"PHP=$PhpRoot\php.exe`"",
"set `"ROOT=$ScadaRoot`"",
"set `"PORT=$Port`"",
"set `"LOG=$logsDir\scada-dashboard-startup.log`"",
"if not exist `"%PHP%`" (",
"  echo [%date% %time%] ERROR: PHP not found at %PHP%>> `"%LOG%`"",
"  exit /b 1",
")",
"for /f `"tokens=5`" %%P in ('netstat -ano ^| findstr `":%PORT% .*LISTENING`"') do (",
"  taskkill /PID %%P /F >nul 2>&1",
")",
"echo [%date% %time%] Starting SCADA dashboard on 0.0.0.0:%PORT% root=%ROOT%>> `"%LOG%`"",
"start `"`" /B `"%PHP%`" -S 0.0.0.0:%PORT% -t `"%ROOT%`"",
"exit /b 0"
) | Set-Content -Path $startCmd -Encoding ASCII

$ruleName = "ChennaiSCADA Dashboard $Port"
if (-not (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow | Out-Null
    Write-Host "Firewall rule created: TCP $Port" -ForegroundColor Green
}

$existing = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
if ($existing) {
    Stop-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false
}
$action = New-ScheduledTaskAction -Execute 'cmd.exe' -Argument "/c `"$startCmd`""
$trigger = New-ScheduledTaskTrigger -AtStartup
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable
Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Settings $settings -RunLevel Highest -User 'SYSTEM' | Out-Null
Write-Host "Registered startup task: $TaskName" -ForegroundColor Green

if ($Start) {
    & $startCmd
    Start-Sleep 2
    $code = (curl.exe -s -o NUL -w '%{http_code}' "http://127.0.0.1:$Port/")
    Write-Host "Health check http://127.0.0.1:$Port/ -> HTTP $code" -ForegroundColor $(if ($code -eq '200') { 'Green' } else { 'Yellow' })
}

Write-Host "`nFile_5000 INSTALL COMPLETE" -ForegroundColor Green
Write-Host "Dashboard: http://<server-ip>:$Port/index.php" -ForegroundColor Cyan
Write-Host "Channel view: http://<server-ip>:$Port/channel1.php" -ForegroundColor Cyan
