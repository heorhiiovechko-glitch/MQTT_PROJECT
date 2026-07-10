# Updates SMS provider in va_master (ChennaiSCADA sms_provider_config + legacy sms_alert).
# Usage: powershell -File scripts/patch-sms-config.ps1 -ConfigFile scripts/windops.config.json

param(
    [string]$ConfigFile = "",
    [switch]$WhatIf
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Split-Path -Parent $ScriptDir

. (Join-Path $ScriptDir "lib\windops-config.ps1")

if (-not $ConfigFile) {
    $ConfigFile = Join-Path $RepoRoot "scripts\windops.config.json"
    if (-not (Test-Path $ConfigFile)) {
        $ConfigFile = Join-Path $RepoRoot "scripts\windops.config.json.example"
    }
}

$cfg = Resolve-WindOpsConfig -ConfigFile $ConfigFile
$sms = $cfg.sms

if (-not $sms.apiUrl -or -not $cfg.mysql.password -or $cfg.mysql.password -eq "CHANGE_ME") {
    Write-Warning "SMS or MySQL password not configured - skipping SMS DB patch"
    exit 0
}

$mysqlExe = Get-Command mysql -ErrorAction SilentlyContinue
if (-not $mysqlExe) {
    $candidates = @(
        "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe",
        "C:\Program Files\MySQL\MySQL Server 5.7\bin\mysql.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { $mysqlExe = @{ Source = $c }; break }
    }
}
if (-not $mysqlExe) {
    Write-Warning "mysql.exe not found - skipping SMS DB patch (configure via ChennaiSCADA Admin SQL)"
    exit 0
}

$enabled = if ($sms.enabled) { "1" } else { "0" }
$provider = $sms.provider
$apiUrl = $sms.apiUrl
$apiKey = $sms.apiKey
$clientId = $sms.clientId
$senderId = $sms.senderId
$extra = $sms.extra

$sql = @"
USE $($cfg.mysql.database);
UPDATE system_settings SET svalue='$enabled', updated_at=UTC_TIMESTAMP() WHERE skey='sms.enabled';
UPDATE sms_provider_config SET is_active=0 WHERE is_active=1 AND name <> '$provider';
INSERT INTO sms_provider_config(name, api_url, sender_id, api_key, client_id, extra, is_active)
VALUES ('$provider', '$apiUrl', '$senderId', '$apiKey', '$clientId', '$extra', 1)
ON DUPLICATE KEY UPDATE
  api_url=VALUES(api_url),
  sender_id=VALUES(sender_id),
  api_key=VALUES(api_key),
  client_id=VALUES(client_id),
  extra=VALUES(extra),
  is_active=1;
UPDATE sms_alert SET
  smsservername='$provider',
  smshttplink='$apiUrl',
  smsenable='$enabled',
  smsapikey='$apiKey',
  smsclientid='$clientId',
  smssid='$senderId',
  smsfkey='$extra'
WHERE EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema='$($cfg.mysql.database)' AND table_name='sms_alert');
"@

if ($WhatIf) {
    Write-Host "[WhatIf] Would run SMS SQL against $($cfg.mysql.host):$($cfg.mysql.port)" -ForegroundColor Yellow
    Write-Host $sql
    exit 0
}

$env:MYSQL_PWD = $cfg.mysql.password
& $mysqlExe.Source -h $cfg.mysql.host -P $cfg.mysql.port -u $cfg.mysql.user -e $sql 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Warning "SMS SQL patch failed (tables may not exist yet - configure after ChennaiSCADA install)"
    exit 1
}

Write-Host "[OK] SMS provider patched in $($cfg.mysql.database)" -ForegroundColor Green
