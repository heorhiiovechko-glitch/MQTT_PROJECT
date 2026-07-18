<#
  install-scada-dashboard-service.ps1
  Exposes the legacy SCADA PHP dashboard (D:\Scada) on port 8080 for external access.
  - Opens Windows Firewall TCP 8080
  - Registers a startup scheduled task (AtStartup) to run PHP built-in server on 0.0.0.0:8080
  Run elevated.
#>
[CmdletBinding()]
param(
    [int]$Port = 8080,
    [string]$ScadaRoot = 'D:\Scada',
    [string]$TaskName = 'ChennaiSCADA-Dashboard'
)
$ErrorActionPreference = 'Stop'

$scriptPath = 'D:\MQTT\backend\scripts\start-scada-dashboard.cmd'
if (-not (Test-Path $scriptPath)) { throw "Missing startup script: $scriptPath" }
if (-not (Test-Path $ScadaRoot)) { throw "Missing SCADA root: $ScadaRoot" }

$ruleName = 'ChennaiSCADA Dashboard 8080'
if (-not (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow | Out-Null
    Write-Host "Created firewall rule: $ruleName (TCP $Port)" -ForegroundColor Green
} else {
    Write-Host "Firewall rule already present: $ruleName" -ForegroundColor Yellow
}

$existing = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
if ($existing) {
    Stop-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false
}

$action = New-ScheduledTaskAction -Execute 'cmd.exe' -Argument "/c `"$scriptPath`""
$trigger = New-ScheduledTaskTrigger -AtStartup
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable
Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Settings $settings -RunLevel Highest -User 'SYSTEM' | Out-Null
Write-Host "Registered scheduled task: $TaskName (AtStartup)" -ForegroundColor Green

& $scriptPath
Start-Sleep 2
$code = (curl.exe -s -o NUL -w '%{http_code}' "http://127.0.0.1:$Port/")
Write-Host "Local health check http://127.0.0.1:$Port/ -> HTTP $code" -ForegroundColor $(if ($code -eq '200') { 'Green' } else { 'Red' })
Write-Host "`nExternal URL: http://103.38.50.83:$Port/" -ForegroundColor Cyan
Write-Host "Login: http://103.38.50.83:$Port/index.php" -ForegroundColor Cyan
Write-Host "Dashboard: http://103.38.50.83:$Port/dashboard.php" -ForegroundColor Cyan
Write-Host "Database mgmt: http://103.38.50.83:$Port/database_management.php" -ForegroundColor Cyan
