<#
  Create or reset the ChennaiSCADA MySQL application user.
  Run as Administrator after importing va_master.

  Usage:
    .\Create-ScadaDbUser.ps1
    .\Create-ScadaDbUser.ps1 -SqlPass "MyCustomPass"
#>
[CmdletBinding()]
param(
    [string]$SqlUser = "chennai_scada_app",
    [string]$SqlPass = "ChennaiSCADA_App_2026",
    [string]$SqlMasterDb = "va_master",
    [string]$RootUser = "root",
    [string]$RootPassword = "",
    [switch]$PromptForPassword
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "lib\scada-mysql.ps1")

Write-Host "=== Create ChennaiSCADA DB user ===" -ForegroundColor Cyan
New-ScadaDbUser -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb `
    -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword

$check = Test-VaMasterReady -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb -MinDevices 0
Write-Host "[OK] User $SqlUser ready on $SqlMasterDb ($($check.TableCount) tables)" -ForegroundColor Green
