<#
  Pre-flight checks before installing File_8888 / File_5000.
  Usage: .\Test-ScadaPrereqs.ps1 -ServerIp 64.202.189.237
#>
[CmdletBinding()]
param(
    [string]$ServerIp = "",
    [string]$SqlUser = "chennai_scada_app",
    [string]$SqlPass = "ChennaiSCADA_App_2026",
    [string]$SqlMasterDb = "va_master"
)
$ErrorActionPreference = "Continue"
. (Join-Path $PSScriptRoot "lib\scada-mysql.ps1")

Write-Host "=== ChennaiSCADA pre-flight ===" -ForegroundColor Cyan

if (-not $ServerIp) {
    $ServerIp = (Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue |
        Where-Object { $_.IPAddress -notlike '127.*' -and $_.PrefixOrigin -ne 'WellKnown' } |
        Select-Object -First 1 -ExpandProperty IPAddress)
    if ($ServerIp) { Write-Host "Detected server IP: $ServerIp" -ForegroundColor DarkGray }
}

$mysqlSvc = Get-Service MySQL80 -ErrorAction SilentlyContinue
if ($mysqlSvc) {
    Write-Host "MySQL80: $($mysqlSvc.Status) ($($mysqlSvc.StartType))" -ForegroundColor $(if ($mysqlSvc.Status -eq 'Running') { 'Green' } else { 'Red' })
} else {
    Write-Host "MySQL80: NOT INSTALLED" -ForegroundColor Red
}

$port3306 = Get-NetTCPConnection -LocalPort 3306 -State Listen -ErrorAction SilentlyContinue
if ($port3306) {
    Write-Host "Port 3306: LISTENING (PID $($port3306.OwningProcess))" -ForegroundColor Green
    if ($mysqlSvc -and $mysqlSvc.Status -ne 'Running') {
        Write-Warning "Port 3306 is in use but MySQL80 is not Running - another MySQL instance may be active"
        Write-Warning "Use the existing instance, or stop the other service before starting MySQL80"
    }
} else {
    Write-Host "Port 3306: NOT listening" -ForegroundColor Red
    if ($mysqlSvc -and $mysqlSvc.Status -eq 'Running') {
        Write-Warning "MySQL80 is Running but port 3306 is not listening - check my.ini port setting"
    }
}

$check = Test-VaMasterReady -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb
Write-Host "va_master tables: $($check.TableCount)" -ForegroundColor $(if ($check.TableCount -gt 5) { 'Green' } else { 'Yellow' })
Write-Host "device_register rows: $($check.DeviceCount)" -ForegroundColor $(if ($check.DeviceCount -gt 0) { 'Green' } else { 'Red' })

if ($check.Issues) {
    foreach ($issue in $check.Issues) { Write-Warning $issue }
}

foreach ($port in @(8888, 5000)) {
    $c = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
    if ($c) {
        Write-Host "Port ${port}: LISTENING on $($c.LocalAddress)" -ForegroundColor Green
    } else {
        Write-Host "Port ${port}: not listening (OK before install)" -ForegroundColor DarkGray
    }
}

if ($ServerIp) {
    $c8888 = Get-NetTCPConnection -LocalPort 8888 -State Listen -ErrorAction SilentlyContinue
    if ($c8888 -and $c8888.LocalAddress -ne '127.0.0.1') {
        Write-Host "Tip: test TCP 8888 with: Test-NetConnection -ComputerName $ServerIp -Port 8888" -ForegroundColor DarkGray
        Write-Host '     (127.0.0.1 will fail if listener binds to server IP only)' -ForegroundColor DarkGray
    }
}

if ($check.Ok) {
    Write-Host "`n[OK] Ready to install File_8888 / File_5000" -ForegroundColor Green
    exit 0
}

Write-Host "`n[BLOCKED] Fix database issues before installing services" -ForegroundColor Red
Write-Host "  1. cd commands; .\Import-VaMaster.ps1 -SqlFile <path> -RecreateUser" -ForegroundColor Yellow
Write-Host "  2. .\Test-ScadaPrereqs.ps1" -ForegroundColor Yellow
exit 1
