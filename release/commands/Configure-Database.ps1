<#
  Configure database connection for ChennaiSCADA install.
  SAFE for servers that already have a database - never drops or imports unless you ask.

  Usage - EXISTING database (most common on customer servers):
    .\Configure-Database.ps1 -UseExisting -SqlUser vscada -SqlPass their_password -PromptForPassword

  Usage - NEW server (empty, import backup):
    .\Configure-Database.ps1 -ImportFrom "C:\scada\va_master.sql" -RecreateUser -PromptForPassword

  Usage - REPLACE existing (DESTRUCTIVE - deletes all data):
    .\Configure-Database.ps1 -ImportFrom "C:\scada\va_master.sql" -FreshImport -ConfirmWipe -PromptForPassword
#>
[CmdletBinding(DefaultParameterSetName = 'Detect')]
param(
    [string]$SqlServer = "localhost",
    [string]$SqlPort = "3306",
    [string]$SqlMasterDb = "va_master",
    [string]$SqlUser = "chennai_scada_app",
    [string]$SqlPass = "ChennaiSCADA_App_2026",
    [string]$RootUser = "root",
    [string]$RootPassword = "",
    [string]$ImportFrom = "",
    [switch]$UseExisting,
    [switch]$FreshImport,
    [switch]$ConfirmWipe,
    [switch]$RecreateUser,
    [switch]$PromptForPassword,
    [switch]$SaveConfig,
    [Parameter(ParameterSetName = 'Detect')]
    [switch]$DetectOnly
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "lib\scada-mysql.ps1")

Write-Host "=== Configure ChennaiSCADA database ===" -ForegroundColor Cyan

$state = Get-VaMasterState -SqlMasterDb $SqlMasterDb -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword

if ($DetectOnly -or (-not $UseExisting -and -not $ImportFrom -and -not $FreshImport)) {
    Write-Host "Detected: DB exists=$($state.DbExists)  devices=$($state.DeviceCount)  recommendation=$($state.Recommendation)" -ForegroundColor DarkGray
    if ($state.Recommendation -eq 'use_existing') {
        Write-Host ""
        Write-Host "This server already has va_master with $($state.DeviceCount) device(s)." -ForegroundColor Green
        Write-Host "Run again with -UseExisting and the customer's MySQL username/password:" -ForegroundColor Yellow
        Write-Host '  .\Configure-Database.ps1 -UseExisting -SqlUser <username> -SqlPass <password>' -ForegroundColor White
        return
    }
    if (-not $ImportFrom) {
        Write-Host ""
        Write-Host "No production database found. Provide a backup file:" -ForegroundColor Yellow
        Write-Host '  .\Configure-Database.ps1 -ImportFrom "C:\path\va_master.sql" -RecreateUser -PromptForPassword' -ForegroundColor White
        return
    }
}

if ($UseExisting) {
    Write-Host "Mode: USE EXISTING DATABASE (no import, no drop)" -ForegroundColor Green
    if (-not $SqlUser -or -not $SqlPass) {
        throw "Pass -SqlUser and -SqlPass for the existing MySQL account."
    }
    $check = Test-VaMasterReady -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb
    if (-not $check.Ok) {
        foreach ($issue in $check.Issues) { Write-Warning $issue }
        throw "Cannot use existing database with these credentials. Check username/password and grants."
    }
    Write-Host "[OK] Connected to existing $SqlMasterDb ($($check.DeviceCount) devices, $($check.TableCount) tables)" -ForegroundColor Green

    $patch = Get-ScadaSqlFile -FileName "fix-scada-schema.sql" -FromDir $PSScriptRoot
    if ($patch) {
        Write-Host "Applying idempotent schema patch (safe on existing DB)..." -ForegroundColor DarkGray
        try {
            Import-MySqlFile -SqlFile $patch -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
        } catch {
            Write-Warning "Schema patch note: $($_.Exception.Message)"
        }
    }
}
elseif ($ImportFrom -or $FreshImport) {
    $sqlFile = $ImportFrom
    if (-not $sqlFile) { throw "Pass -ImportFrom <path\to\backup.sql>" }

    if ($state.DbExists -and $state.DeviceCount -gt 0) {
        if (-not ($FreshImport -and $ConfirmWipe)) {
            throw @"
EXISTING DATABASE WITH DATA DETECTED ($($state.DeviceCount) devices).
Import would DELETE all customer data.

To keep the existing database:
  .\Configure-Database.ps1 -UseExisting -SqlUser <user> -SqlPass <pass>

To REPLACE everything (destructive):
  .\Configure-Database.ps1 -ImportFrom `"$sqlFile`" -FreshImport -ConfirmWipe -PromptForPassword
"@
        }
        Write-Host "Mode: FRESH IMPORT (will DROP $SqlMasterDb)" -ForegroundColor Red
        & (Join-Path $PSScriptRoot "Import-VaMaster.ps1") -SqlFile $sqlFile -FreshImport -ConfirmWipe `
            -SqlMasterDb $SqlMasterDb -SqlUser $SqlUser -SqlPass $SqlPass `
            -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword `
            -RecreateUser:$RecreateUser
    }
    else {
        Write-Host "Mode: IMPORT into empty/new database (no drop needed)" -ForegroundColor Yellow
        & (Join-Path $PSScriptRoot "Import-VaMaster.ps1") -SqlFile $sqlFile `
            -SqlMasterDb $SqlMasterDb -SqlUser $SqlUser -SqlPass $SqlPass `
            -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword `
            -RecreateUser:$RecreateUser
    }
}
else {
    throw "Specify -UseExisting, -ImportFrom, or run without flags for auto-detect."
}

if ($SaveConfig) {
    Save-ScadaDbConfig -Config @{
        sqlServer   = $SqlServer
        sqlPort     = $SqlPort
        sqlMasterDb = $SqlMasterDb
        sqlUser     = $SqlUser
        sqlPass     = $SqlPass
        mode        = if ($UseExisting) { "existing" } else { "imported" }
    } -FromDir $PSScriptRoot
    Write-Host "Saved config -> $(Join-Path $PSScriptRoot 'scada-db.config.json')" -ForegroundColor DarkGray
}

Write-Host "[OK] Database configuration complete" -ForegroundColor Green
Write-Host "Install services with:" -ForegroundColor Cyan
Write-Host "  .\Install-All.ps1 -ServerIp <IP> -SqlUser $SqlUser -SqlPass <password> -UseExistingDatabase -Start" -ForegroundColor White
