# WindOps Phase B - unified package installer
# Legacy ChennaiSCADA (TCP 8888/8881, 2-way commands, SMS) + MQTT stack (EMQX, backend, dashboard)
#
# Prerequisites: Node.js 20 LTS, EMQX 5.x, ChennaiSCADA installed, MySQL running
#
# Usage:
#   copy scripts\windops.config.json.example scripts\windops.config.json
#   edit windops.config.json (MySQL password, SMS keys, server IP)
#   powershell -ExecutionPolicy Bypass -File scripts\install-windops.ps1
#
# Or with inline overrides:
#   powershell -ExecutionPolicy Bypass -File scripts\install-windops.ps1 `
#     -ServerIp 103.38.50.83 -MySqlPassword "secret" -InstallStartup

#Requires -RunAsAdministrator

param(
    [string]$ConfigFile = "",
    [string]$ServerIp = "",
    [string]$RepoRoot = "",
    [string]$EmqxBin = "",
    [string]$MySqlHost = "",
    [string]$MySqlUser = "",
    [string]$MySqlPassword = "",
    [string]$MySqlDatabase = "",
    [int]$MySqlPort = 0,
    [int]$ApiPort = 0,
    [int]$DashboardPort = 0,
    [int]$TcpPort8888 = 0,
    [int]$TcpPort8881 = 0,
    [string]$VersatileAppConfig = "",
    [switch]$InstallStartup,
    [switch]$SkipBuild,
    [switch]$WhatIf
)

$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $RepoRoot) { $RepoRoot = Split-Path -Parent $ScriptDir }

. (Join-Path $ScriptDir "lib\windops-config.ps1")

if (-not $ConfigFile) {
    $ConfigFile = Join-Path $ScriptDir "windops.config.json"
    if (-not (Test-Path $ConfigFile)) {
        $ConfigFile = Join-Path $ScriptDir "windops.config.json.example"
        Write-Host "Using example config - copy to windops.config.json and set MySQL password" -ForegroundColor Yellow
    }
}

$overrides = @{}
if ($ServerIp) { $overrides["server.ip"] = $ServerIp }
if ($RepoRoot) { $overrides["paths.repoRoot"] = $RepoRoot }
if ($EmqxBin) { $overrides["paths.emqxBin"] = $EmqxBin }
if ($MySqlHost) { $overrides["mysql.host"] = $MySqlHost }
if ($MySqlUser) { $overrides["mysql.user"] = $MySqlUser }
if ($MySqlPassword) { $overrides["mysql.password"] = $MySqlPassword }
if ($MySqlDatabase) { $overrides["mysql.database"] = $MySqlDatabase }
if ($MySqlPort -gt 0) { $overrides["mysql.port"] = $MySqlPort }
if ($ApiPort -gt 0) { $overrides["ports.api"] = $ApiPort }
if ($DashboardPort -gt 0) { $overrides["ports.dashboard"] = $DashboardPort }
if ($TcpPort8888 -gt 0) { $overrides["ports.tcp8888"] = $TcpPort8888 }
if ($TcpPort8881 -gt 0) { $overrides["ports.tcp8881"] = $TcpPort8881 }
if ($VersatileAppConfig) { $overrides["paths.versatileAppConfig"] = $VersatileAppConfig }

$cfg = Resolve-WindOpsConfig -ConfigFile $ConfigFile -Overrides $overrides

$Backend = Join-Path $cfg.paths.repoRoot "backend"
$Dashboard = Join-Path $cfg.paths.repoRoot "windflow-vision-main"
$EmqxBinPath = $cfg.paths.emqxBin

function Write-Step($msg) { Write-Host "`n=== $msg ===" -ForegroundColor Cyan }
function Write-Ok($msg) { Write-Host "  [OK] $msg" -ForegroundColor Green }
function Write-Warn($msg) { Write-Host "  [WARN] $msg" -ForegroundColor Yellow }

Write-Step "WindOps Phase B - $($cfg.server.ip)"

# --- 1. Log directories ---
Write-Step "1. Log paths"
$logDirs = @(
    $cfg.logs.windopsBackend,
    (Split-Path $cfg.logs.windopsDatabase -Parent),
    $cfg.logs.chennaiScada8888,
    $cfg.logs.chennaiScada8881,
    $cfg.logs.chennaiScadaWatchdog
)
foreach ($d in $logDirs) {
    if ($d -and -not $WhatIf) {
        New-Item -ItemType Directory -Force -Path $d | Out-Null
    }
}
Write-Ok "Log directories ready (see scripts/windops.config.json logs section)"

# --- 2. Patch ChennaiSCADA + VersatileApp configs ---
Write-Step "2. SCADA configuration (MySQL, IP, ports, logs)"
$patchArgs = @{ ConfigFile = $ConfigFile }
if ($WhatIf) { $patchArgs.WhatIf = $true }
& (Join-Path $ScriptDir "patch-scada-config.ps1") @patchArgs
& (Join-Path $ScriptDir "patch-versatile-config.ps1") @patchArgs

# --- 3. SMS vendor ---
Write-Step "3. SMS vendor configuration"
& (Join-Path $ScriptDir "patch-sms-config.ps1") @patchArgs

# --- 4. Backend MQTT stack ---
if (-not $SkipBuild) {
    Write-Step "4. Backend API + ingestion"
    Push-Location $Backend
    if (-not (Test-Path ".env")) {
        Copy-Item ".env.example" ".env"
        Write-Ok "Created backend/.env from example"
    }

    $envPath = Join-Path $Backend ".env"
    $envLines = Get-Content $envPath
    $envMap = @{
        "API_HOST" = "0.0.0.0"
        "API_PORT" = [string]$cfg.ports.api
        "UNREGISTERED_LOG_PATH" = "./logs/unregistered_devices.log"
        "EMBEDDED_MQTT" = "false"
        "MQTT_TOPIC_COMMAND" = "windops/devices/{imei}/command"
        "COMMAND_MODE" = "both"
        "SCADA_CUSTOMER_DB" = "va_sangeeth"
        "SMS_ENABLED" = if ($cfg.sms.enabled) { "true" } else { "false" }
        "SMS_API_URL" = "https://sms.nettyfish.com/vendorsms/pushsms.aspx?apikey={apikey}&clientId={clientid}&msg={message}&sid={sender}&msisdn={mobile}"
        "SMS_API_KEY" = ($cfg.sms.apiKey -replace '^apikey=', '')
        "SMS_CLIENT_ID" = ($cfg.sms.clientId -replace '^&clientId=', '')
        "SMS_SENDER_ID" = $cfg.sms.senderId
    }
    if ($cfg.mysql.password -and $cfg.mysql.password -ne "CHANGE_ME") {
        $pwd = $cfg.mysql.password
        $envMap["SQL_ROOT_URL"] = "mysql://$($cfg.mysql.user):$pwd@$($cfg.mysql.host):$($cfg.mysql.port)/$($cfg.mysql.database)"
    }
    $newLines = @()
    $seen = @{}
    foreach ($line in $envLines) {
        if ($line -match '^([A-Z_]+)=') {
            $key = $Matches[1]
            if ($envMap.ContainsKey($key)) {
                $newLines += "$key=$($envMap[$key])"
                $seen[$key] = $true
                continue
            }
        }
        $newLines += $line
    }
    foreach ($key in $envMap.Keys) {
        if (-not $seen[$key]) { $newLines += "$key=$($envMap[$key])" }
    }
    if (-not $WhatIf) {
        $newLines | Set-Content -Encoding utf8 $envPath
        npm install --no-fund --no-audit
        npm run build
        node scripts/migrate-sqlite.mjs
        if (Test-Path (Join-Path $EmqxBinPath "emqx.cmd")) {
            node scripts/setup-emqx-auth.mjs
        }
    }
    Write-Ok "Backend built (API :$($cfg.ports.api))"
    Pop-Location

    Write-Step "5. React dashboard"
    Push-Location $Dashboard
    @"
VITE_WINDOPS_API_URL=http://$($cfg.server.ip):$($cfg.ports.api)
"@ | Set-Content -Encoding utf8 ".env"
    if (-not $WhatIf) {
        npm install --no-fund --no-audit
        npm run build
    }
    Write-Ok "Dashboard built (http://$($cfg.server.ip):$($cfg.ports.dashboard))"
    Pop-Location
} else {
    Write-Warn "SkipBuild - assuming backend and dashboard already built"
}

# --- 5. EMQX check ---
Write-Step "6. EMQX broker"
if (Test-Path (Join-Path $EmqxBinPath "emqx.cmd")) {
    Push-Location $EmqxBinPath
    $emqxStatus = & .\emqx.cmd ctl status 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Warn "EMQX not running - start with: cd $EmqxBinPath; .\emqx.cmd start"
    } else {
        Write-Ok "EMQX running (TLS :$($cfg.ports.mqttTls))"
    }
    Pop-Location
} else {
    Write-Warn "EMQX not found at $EmqxBinPath"
}

# --- 6. Firewall ---
Write-Step "7. Firewall rules"
$fwPorts = @(
    $cfg.ports.api,
    $cfg.ports.dashboard,
    $cfg.ports.mqttTls,
    $cfg.ports.tcp8888,
    $cfg.ports.tcp8881
)
foreach ($port in $fwPorts) {
    $ruleName = "WindOps TCP $port"
    $existing = Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue
    if (-not $existing -and -not $WhatIf) {
        try {
            New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Action Allow -Protocol TCP -LocalPort $port | Out-Null
            Write-Ok "Firewall allow TCP $port"
        } catch {
            Write-Warn "Could not add firewall rule for $port"
        }
    } elseif ($existing) {
        Write-Ok "Firewall rule exists for $port"
    }
}

# --- 7. Windows startup tasks ---
if ($InstallStartup) {
    Write-Step "8. Register startup tasks (reboot survival)"
    $startupScript = Join-Path $Backend "scripts\install-startup.ps1"
    if (Test-Path $startupScript) {
        & $startupScript -RepoRoot $cfg.paths.repoRoot
    } else {
        Write-Warn "install-startup.ps1 not found in backend/scripts"
    }
}

# --- 8. ChennaiSCADA services ---
Write-Step "9. ChennaiSCADA services (2-way TCP)"
$scadaServices = @("ChennaiSCADA_8888", "ChennaiSCADA_8881", "ChennaiSCADA_Watchdog")
foreach ($svc in $scadaServices) {
    $s = Get-Service -Name $svc -ErrorAction SilentlyContinue
    if ($s) {
        Write-Ok "$svc - $($s.Status) (TCP commands via device_status + gateway_command_log)"
    } else {
        Write-Warn "$svc not installed - run ChennaiSCADA-Setup first"
    }
}

Write-Step "Install complete"
Write-Host @"

  CLIENT CHECKLIST (Phase B package)
  --------------------------------
  [1] Log paths        - configured in scripts/windops.config.json
  [2] 2-way TCP        - ChennaiSCADA_8888 on :$($cfg.ports.tcp8888)
                          Queue: node backend/scripts/queue-turbine-command.mjs <IMEI> start|stop|pause|reset
  [3] MySQL override   - ChennaiSCADA *.exe.config + optional VersatileApp.exe.config
  [4] SMS vendor       - va_master.sms_provider_config (patch-sms-config.ps1)
  [5] IP/ports         - single config file (server, 8888, 8881, 8883, 3001, 4173, MySQL)

  URLs:
    Dashboard:  http://$($cfg.server.ip):$($cfg.ports.dashboard)/
    API:        http://$($cfg.server.ip):$($cfg.ports.api)/api/turbines
    MQTT TLS:   $($cfg.server.ip):$($cfg.ports.mqttTls)
    TCP ingest: $($cfg.server.ip):$($cfg.ports.tcp8888)

  Logs:
    WindOps backend:     $($cfg.logs.windopsBackend)
    Unregistered IMEIs:  $($cfg.logs.windopsUnregistered)
    SQLite DB:           $($cfg.logs.windopsDatabase)
    ChennaiSCADA 8888:   $($cfg.logs.chennaiScada8888)
    ChennaiSCADA 8881:   $($cfg.logs.chennaiScada8881)
    Legacy per-IMEI:     $($cfg.paths.legacyDeviceLogDir)\Type11_{IMEI}.txt

  Verify:
    powershell -File scripts\verify-package.ps1 -ConfigFile $ConfigFile

  Register auto-start on reboot:
    powershell -File scripts\install-windops.ps1 -InstallStartup

"@ -ForegroundColor Green
