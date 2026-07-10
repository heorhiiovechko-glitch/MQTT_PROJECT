# Verifies all 5 client package requirements against live server state.
# Usage: powershell -File scripts/verify-package.ps1

param(
    [string]$ConfigFile = ""
)

$ErrorActionPreference = "Continue"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Split-Path -Parent $ScriptDir

. (Join-Path $ScriptDir "lib\windops-config.ps1")

if (-not $ConfigFile) {
    $ConfigFile = Join-Path $ScriptDir "windops.config.json"
    if (-not (Test-Path $ConfigFile)) {
        $ConfigFile = Join-Path $ScriptDir "windops.config.json.example"
    }
}

$cfg = Resolve-WindOpsConfig -ConfigFile $ConfigFile

function Test-PortUp([int]$Port) {
    return [bool](Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue)
}

function Write-Check([string]$Num, [string]$Label, [bool]$Ok, [string]$Detail) {
    $icon = if ($Ok) { "PASS" } else { "FAIL" }
    $color = if ($Ok) { "Green" } else { "Red" }
    Write-Host "  [$icon] $Num. $Label" -ForegroundColor $color
    if ($Detail) { Write-Host "         $Detail" -ForegroundColor DarkGray }
}

Write-Host "`n=== WindOps Phase B Package Verification ===" -ForegroundColor Cyan
Write-Host "Config: $ConfigFile`n"

# 1. Log paths
$logChecks = @(
    $cfg.logs.windopsBackend,
    $cfg.logs.chennaiScada8888,
    $cfg.logs.chennaiScada8881
) | Where-Object { $_ }
$logsOk = ($logChecks | Where-Object { Test-Path $_ }).Count -ge 2
Write-Check "1" "Log paths configured and directories exist" $logsOk `
    "backend=$($cfg.logs.windopsBackend); scada8888=$($cfg.logs.chennaiScada8888)"

# 2. Two-way TCP
$svc8888 = Get-Service -Name "ChennaiSCADA_8888" -ErrorAction SilentlyContinue
$tcpOk = ($svc8888 -and $svc8888.Status -eq "Running" -and (Test-PortUp $cfg.ports.tcp8888))
$queueScript = Join-Path $cfg.paths.repoRoot "backend\scripts\queue-turbine-command.mjs"
$hasQueue = Test-Path $queueScript
Write-Check "2" "2-way TCP command path (ChennaiSCADA_8888)" ($tcpOk -and $hasQueue) `
    "Service=$($svc8888.Status); :$($cfg.ports.tcp8888) listening=$(Test-PortUp $cfg.ports.tcp8888); queue-script=$hasQueue"

# 3. MySQL config override
$scadaConfig = Join-Path $cfg.paths.chennaiScadaDir "ChennaiSCADA_8888.exe.config"
$mysqlOk = $false
if (Test-Path $scadaConfig) {
    [xml]$xml = Get-Content $scadaConfig
    $dbVal = ($xml.configuration.appSettings.add | Where-Object { $_.key -eq "ChennaiSCADA.MasterDb" }).value
    $mysqlOk = $dbVal -and $dbVal -match "Uid=$([regex]::Escape($cfg.mysql.user))"
}
Write-Check "3" "MySQL credentials in SCADA config" $mysqlOk `
    "Config=$scadaConfig; user=$($cfg.mysql.user)"

# 4. SMS vendor
$smsOk = $cfg.sms.apiUrl -and $cfg.sms.provider
Write-Check "4" "SMS vendor in package config" $smsOk `
    "provider=$($cfg.sms.provider); url=$($cfg.sms.apiUrl)"

# 5. IP and ports
$portsOk = $cfg.server.ip -and $cfg.ports.tcp8888 -and $cfg.ports.mqttTls -and $cfg.ports.api
$listening = @($cfg.ports.tcp8888, $cfg.ports.tcp8881, $cfg.ports.mqttTls, $cfg.ports.api, $cfg.ports.dashboard) |
    Where-Object { Test-PortUp $_ }
Write-Check "5" "IP/ports in unified config" $portsOk `
    "IP=$($cfg.server.ip); listening=$($listening -join ',')"

Write-Host "`n--- Services ---" -ForegroundColor Yellow
@("ChennaiSCADA_8888", "ChennaiSCADA_8881", "ChennaiSCADA_Watchdog", "MySQL80") | ForEach-Object {
    $s = Get-Service -Name $_ -ErrorAction SilentlyContinue
    if ($s) { Write-Host "  $($s.Name): $($s.Status)" }
}

Write-Host "`n--- WindOps tasks ---" -ForegroundColor Yellow
@("WindOps-EMQX", "WindOps-Backend", "WindOps-Dashboard") | ForEach-Object {
    $t = Get-ScheduledTask -TaskName $_ -ErrorAction SilentlyContinue
    if ($t) { Write-Host "  $_`: $($t.State)" } else { Write-Host "  $_`: MISSING" -ForegroundColor Red }
}

$allPass = $logsOk -and $tcpOk -and $hasQueue -and $mysqlOk -and $smsOk -and $portsOk
Write-Host "`nOverall: $(if ($allPass) { 'READY for client sign-off' } else { 'GAPS remain - see FAIL items above' })" -ForegroundColor $(if ($allPass) { "Green" } else { "Yellow" })
