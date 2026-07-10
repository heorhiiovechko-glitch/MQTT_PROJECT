# Patches legacy VersatileApp.exe.config (encrypted IP/port/MySQL + plaintext SMS).
# Usage: powershell -File scripts/patch-versatile-config.ps1 -ConfigFile scripts/windops.config.json

param(
    [string]$ConfigFile = "",
    [string]$VersatileAppConfig = "",
    [switch]$WhatIf
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Split-Path -Parent $ScriptDir

. (Join-Path $ScriptDir "lib\windops-config.ps1")
. (Join-Path $ScriptDir "lib\versatile-crypto.ps1")

if (-not $ConfigFile) {
    $ConfigFile = Join-Path $RepoRoot "scripts\windops.config.json"
    if (-not (Test-Path $ConfigFile)) {
        $ConfigFile = Join-Path $RepoRoot "scripts\windops.config.json.example"
    }
}

$cfg = Resolve-WindOpsConfig -ConfigFile $ConfigFile
$configPath = $VersatileAppConfig
if (-not $configPath) { $configPath = $cfg.paths.versatileAppConfig }

if (-not $configPath -or -not (Test-Path $configPath)) {
    Write-Warning "VersatileApp.exe.config not found - skipping legacy Versatile patch"
    exit 0
}

[xml]$xml = Get-Content $configPath

$encIp = Encrypt-VersatileString -PlainText $cfg.server.ip
$encPort = Encrypt-VersatileString -PlainText ([string]$cfg.ports.tcp8888)
$encSqlHost = Encrypt-VersatileString -PlainText $cfg.mysql.host
$encSqlPort = Encrypt-VersatileString -PlainText ([string]$cfg.mysql.port)
$encSqlDb = Encrypt-VersatileString -PlainText $cfg.mysql.database
$encSqlUser = Encrypt-VersatileString -PlainText $cfg.mysql.user
$encSqlPass = Encrypt-VersatileString -PlainText $cfg.mysql.password

$versatileUser = $cfg.mysql.versatileDbUser
$versatilePass = $cfg.mysql.versatileDbPassword
if ($versatileUser) {
    Set-VersatileUserSetting -XmlDoc $xml -Name "DB_UN" -Value "`$$versatileUser`$" | Out-Null
}
if ($versatilePass) {
    Set-VersatileUserSetting -XmlDoc $xml -Name "DB_PWD" -Value "`$$versatilePass`$" | Out-Null
}

Set-VersatileUserSetting -XmlDoc $xml -Name "IpAddress" -Value $encIp | Out-Null
Set-VersatileUserSetting -XmlDoc $xml -Name "PortNum" -Value $encPort | Out-Null
Set-VersatileUserSetting -XmlDoc $xml -Name "sqlserver" -Value $encSqlHost | Out-Null
Set-VersatileUserSetting -XmlDoc $xml -Name "sqlport" -Value $encSqlPort | Out-Null
Set-VersatileUserSetting -XmlDoc $xml -Name "sqldb" -Value $encSqlDb | Out-Null
Set-VersatileUserSetting -XmlDoc $xml -Name "sqluser" -Value $encSqlUser | Out-Null
Set-VersatileUserSetting -XmlDoc $xml -Name "sqlpass" -Value $encSqlPass | Out-Null
Set-VersatileUserSetting -XmlDoc $xml -Name "DatabaseName" -Value "`$MYSQL`$" | Out-Null

if ($cfg.sms.apiUrl) {
    Set-VersatileUserSetting -XmlDoc $xml -Name "smsservername" -Value $cfg.sms.provider | Out-Null
    Set-VersatileUserSetting -XmlDoc $xml -Name "smshttplink" -Value $cfg.sms.apiUrl | Out-Null
    Set-VersatileUserSetting -XmlDoc $xml -Name "smsapikey" -Value $cfg.sms.apiKey | Out-Null
    Set-VersatileUserSetting -XmlDoc $xml -Name "smsclientid" -Value $cfg.sms.clientId | Out-Null
    Set-VersatileUserSetting -XmlDoc $xml -Name "smssid" -Value ('&sid=' + $cfg.sms.senderId) | Out-Null
    Set-VersatileUserSetting -XmlDoc $xml -Name "smspass" -Value $cfg.sms.password | Out-Null
    Set-VersatileUserSetting -XmlDoc $xml -Name "smsfkey" -Value $cfg.sms.extra | Out-Null
    Set-VersatileUserSetting -XmlDoc $xml -Name "smsmobilekey" -Value '&msisdn=' | Out-Null
    Set-VersatileUserSetting -XmlDoc $xml -Name "smsmsgkey" -Value '&msg=' | Out-Null
}

if ($WhatIf) {
    Write-Host "[WhatIf] Would patch $configPath" -ForegroundColor Yellow
} else {
    $xml.Save($configPath)
    Write-Host "[OK] Patched VersatileApp config: $configPath" -ForegroundColor Green
}
