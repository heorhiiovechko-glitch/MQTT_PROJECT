<#
  Inspect va_master on this server without changing anything.
  Use this FIRST to decide: keep existing DB or import a new one.

  Usage:
    .\Test-DatabaseState.ps1
    .\Test-DatabaseState.ps1 -SqlUser myuser -SqlPass mypass -PromptForPassword
#>
[CmdletBinding()]
param(
    [string]$SqlMasterDb = "va_master",
    [string]$SqlUser = "",
    [string]$SqlPass = "",
    [string]$RootUser = "root",
    [string]$RootPassword = "",
    [switch]$PromptForPassword
)
$ErrorActionPreference = "Continue"
. (Join-Path $PSScriptRoot "lib\scada-mysql.ps1")

Write-Host "=== Database state check (read-only) ===" -ForegroundColor Cyan

$mysqlSvc = Get-Service MySQL80 -ErrorAction SilentlyContinue
if ($mysqlSvc) {
    Write-Host "MySQL80 service: $($mysqlSvc.Status)" -ForegroundColor $(if ($mysqlSvc.Status -eq 'Running') { 'Green' } else { 'Red' })
} else {
    Write-Host "MySQL80 service: NOT FOUND" -ForegroundColor Red
}

$state = Get-VaMasterState -SqlMasterDb $SqlMasterDb -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword

Write-Host ""
Write-Host "Database '$SqlMasterDb':" -ForegroundColor Cyan
Write-Host "  Exists:           $($state.DbExists)"
Write-Host "  Tables:           $($state.TableCount)"
Write-Host "  device_register:  $(if ($state.HasDeviceRegister) { 'yes' } else { 'NO' })"
Write-Host "  Registered devices: $($state.DeviceCount)"

if ($SqlUser) {
    $app = Test-VaMasterReady -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb -MinDevices 0
    Write-Host ""
    Write-Host "App user '$SqlUser':" -ForegroundColor Cyan
    if ($app.Issues) {
        foreach ($i in $app.Issues) { Write-Warning $i }
    } else {
        Write-Host "  Connection: OK" -ForegroundColor Green
    }
}

Write-Host ""
if ($state.Recommendation -eq 'use_existing') {
    Write-Host "[RECOMMEND] EXISTING DATABASE WITH DATA - do NOT import a backup." -ForegroundColor Green
    Write-Host "  Next: .\Configure-Database.ps1 -UseExisting -SqlUser <user> -SqlPass <pass>" -ForegroundColor Yellow
} elseif ($state.Recommendation -eq 'import_required') {
    Write-Host "[RECOMMEND] Database missing or empty - import a production backup." -ForegroundColor Yellow
    Write-Host "  Next: .\Import-VaMaster.ps1 -SqlFile <backup.sql> -RecreateUser -PromptForPassword" -ForegroundColor Yellow
} else {
    Write-Host "[RECOMMEND] Database exists but has no devices - confirm with customer before importing." -ForegroundColor Yellow
    Write-Host "  Keep existing: .\Configure-Database.ps1 -UseExisting" -ForegroundColor Yellow
    Write-Host "  Import backup:   .\Import-VaMaster.ps1 -SqlFile <backup.sql> -FreshImport -ConfirmWipe" -ForegroundColor Red
}

if ($state.DbExists -and $state.DeviceCount -gt 0) { exit 0 }
if (-not $state.DbExists) { exit 2 }
exit 1
