<#
  Import a customer database dump (va_muthu, va_aalayam, etc.).
  Run after Import-VaMaster.ps1 when device_register.db_name references customer DBs.

  Usage:
    .\Import-CustomerDb.ps1 -SqlFile "C:\scada\va_muthu.sql" -Database va_muthu
    .\Import-CustomerDb.ps1 -SqlFile "C:\backup\customer.sql"   # infers DB name from filename
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SqlFile,
    [string]$Database = "",
    [string]$RootUser = "root",
    [string]$RootPassword = "",
    [switch]$PromptForPassword,
    [switch]$ConfirmWipe
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "lib\scada-mysql.ps1")

if (-not (Test-Path -LiteralPath $SqlFile)) {
    throw "SQL file not found: $SqlFile"
}

if (-not $Database) {
    $base = [System.IO.Path]::GetFileNameWithoutExtension($SqlFile)
    if ($base -match '^va_') {
        $Database = $base
    } else {
        throw "Specify -Database (could not infer from filename: $base)"
    }
}

$sizeKb = [math]::Round((Get-Item -LiteralPath $SqlFile).Length / 1KB, 1)
Write-Host "=== Import $Database from $SqlFile ($sizeKb KB) ===" -ForegroundColor Cyan

$exists = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='$Database';" `
    -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)
if ($exists -eq 1) {
    $tables = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$Database';" `
        -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)
    if ($tables -gt 0 -and -not $ConfirmWipe) {
        throw @"
STOP: Database '$Database' already exists with $tables table(s).
Importing may overwrite customer data.

  Skip if data is already correct.
  To replace: .\Import-CustomerDb.ps1 -SqlFile `"$SqlFile`" -Database $Database -ConfirmWipe -PromptForPassword
"@
    }
    if ($ConfirmWipe) {
        Write-Host "Dropping existing $Database..." -ForegroundColor Red
        Invoke-MySql -Query "DROP DATABASE IF EXISTS $Database;" `
            -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
    }
}

Invoke-MySql -Query "CREATE DATABASE IF NOT EXISTS $Database CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;" `
    -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword

Write-Host "Importing..." -ForegroundColor Yellow
Import-MySqlFile -SqlFile $SqlFile -Database $Database -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword

$tableCount = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$Database';" `
    -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)

Write-Host "[OK] $Database imported ($tableCount tables)" -ForegroundColor Green
