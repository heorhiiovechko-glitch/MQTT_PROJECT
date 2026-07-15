<#
  Import a production va_master SQL dump and verify device_register exists.

  SAFE BY DEFAULT: will NOT drop an existing database that contains devices.
  Use -UseExisting to skip import entirely.

  Usage - NEW / empty server:
    .\Import-VaMaster.ps1 -SqlFile "C:\scada\va_master.sql" -RecreateUser -PromptForPassword

  Usage - KEEP existing database (no import):
    .\Import-VaMaster.ps1 -UseExisting -SqlUser vscada -SqlPass customer_pass

  Usage - REPLACE everything (DESTRUCTIVE):
    .\Import-VaMaster.ps1 -SqlFile "C:\scada\va_master.sql" -FreshImport -ConfirmWipe -PromptForPassword
#>
[CmdletBinding()]
param(
    [string]$SqlFile = "",
    [string]$SqlMasterDb = "va_master",
    [string]$SqlUser = "chennai_scada_app",
    [string]$SqlPass = "ChennaiSCADA_App_2026",
    [string]$RootUser = "root",
    [string]$RootPassword = "",
    [switch]$PromptForPassword,
    [switch]$UseExisting,
    [switch]$FreshImport,
    [switch]$ConfirmWipe,
    [switch]$RecreateUser,
    [switch]$RunSchemaPatch
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "lib\scada-mysql.ps1")

if ($UseExisting) {
    Write-Host "=== Use existing $SqlMasterDb (no import, no drop) ===" -ForegroundColor Green
    $check = Test-VaMasterReady -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb
    if (-not $check.Ok) {
        foreach ($issue in $check.Issues) { Write-Warning $issue }
        throw "Cannot connect to existing database. Check -SqlUser and -SqlPass."
    }
    Write-Host "[OK] Existing database: $($check.DeviceCount) devices, $($check.TableCount) tables" -ForegroundColor Green
    if ($RunSchemaPatch) { Invoke-SchemaPatch }
    exit 0
}

if (-not $SqlFile) {
    throw "Pass -SqlFile <backup.sql> or use -UseExisting to keep the database on this server."
}
if (-not (Test-Path -LiteralPath $SqlFile)) {
    throw "SQL file not found: $SqlFile"
}

$sizeKb = [math]::Round((Get-Item -LiteralPath $SqlFile).Length / 1KB, 1)
Write-Host "=== Import $SqlMasterDb from $SqlFile ($sizeKb KB) ===" -ForegroundColor Cyan

if ($sizeKb -lt 100) {
    Write-Warning "Dump is very small ($sizeKb KB). Production va_master backups are usually 100+ KB."
}

$state = Get-VaMasterState -SqlMasterDb $SqlMasterDb -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword

if ($state.DbExists -and $state.DeviceCount -gt 0) {
    if (-not ($FreshImport -and $ConfirmWipe)) {
        throw @"
STOP: Existing $SqlMasterDb has $($state.DeviceCount) registered device(s).
Importing would DELETE all customer data.

  Keep existing DB:  .\Import-VaMaster.ps1 -UseExisting -SqlUser <user> -SqlPass <pass>
  Replace all data:  .\Import-VaMaster.ps1 -SqlFile `"$SqlFile`" -FreshImport -ConfirmWipe -PromptForPassword
"@
    }
    Write-Host "WARNING: Dropping existing $SqlMasterDb ($($state.DeviceCount) devices)" -ForegroundColor Red
    Invoke-MySql -Query "DROP DATABASE IF EXISTS $SqlMasterDb;" `
        -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
}
elseif (-not $state.DbExists) {
    Write-Host "Creating new database $SqlMasterDb..." -ForegroundColor Yellow
}

Invoke-MySql -Query "CREATE DATABASE IF NOT EXISTS $SqlMasterDb CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;" `
    -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword

Write-Host "Importing (may take several minutes)..." -ForegroundColor Yellow
Import-MySqlFile -SqlFile $SqlFile -Database $SqlMasterDb -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword

if ($RecreateUser) {
    Write-Host "Creating application user $SqlUser..." -ForegroundColor Cyan
    New-ScadaDbUser -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb `
        -RootUser $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
}

if ($RunSchemaPatch) { Invoke-SchemaPatch }

$provision = Get-ScadaSqlFile -FileName "provision-scada-users.sql" -FromDir $PSScriptRoot
if ($provision) {
    Write-Host "Provisioning dashboard users..." -ForegroundColor Cyan
    Import-MySqlFile -SqlFile $provision -Database $SqlMasterDb -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
}

Show-CustomerDbStatus
Assert-VaMasterReady

Write-Host "[OK] $SqlMasterDb import complete" -ForegroundColor Green

function Invoke-SchemaPatch {
    $patch = Get-ScadaSqlFile -FileName "fix-scada-schema.sql" -FromDir $PSScriptRoot
    if ($patch) {
        Write-Host "Running schema patch: $patch" -ForegroundColor Cyan
        try {
            Import-MySqlFile -SqlFile $patch -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
        } catch {
            Write-Warning "Schema patch note: $($_.Exception.Message)"
        }
    }
}

function Show-CustomerDbStatus {
    try {
        $dbNames = Invoke-MySql -Query "SELECT DISTINCT db_name FROM device_register WHERE db_name IS NOT NULL AND db_name <> '' AND db_name <> '$SqlMasterDb';" `
            -Database $SqlMasterDb -User $SqlUser -Password $SqlPass
        if ($dbNames) {
            Write-Host "Customer DBs referenced by devices:" -ForegroundColor Cyan
            foreach ($db in $dbNames) {
                $exists = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='$db';" -User $SqlUser -Password $SqlPass)
                Write-Host "  $db : $(if ($exists) { 'present' } else { 'MISSING - run Import-CustomerDb.ps1' })" -ForegroundColor $(if ($exists) { 'Green' } else { 'Yellow' })
            }
        }
    } catch { }
}

function Assert-VaMasterReady {
    $check = Test-VaMasterReady -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb
    Write-Host "Tables: $($check.TableCount)  Devices: $($check.DeviceCount)" -ForegroundColor $(if ($check.Ok) { 'Green' } else { 'Yellow' })
    if (-not $check.Ok) {
        foreach ($issue in $check.Issues) { Write-Warning $issue }
        throw "Import finished but va_master is not ready for File_8888."
    }
}
