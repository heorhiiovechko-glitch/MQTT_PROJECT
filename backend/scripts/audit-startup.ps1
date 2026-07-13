# WindOps startup/automation audit. Safe to run without admin.
param([string]$RepoRoot = "")
$ErrorActionPreference = "Continue"
if (-not $RepoRoot) {
  $RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
}
$Root = $RepoRoot

function Test-PortListening([int]$Port) {
  $conn = Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue
  return [bool]$conn
}

Write-Host "=== WindOps Startup Audit ===" -ForegroundColor Cyan
Write-Host "Root: $Root`n"

Write-Host "--- Services ---" -ForegroundColor Yellow
$serviceNames = @('MySQL80', 'emqx', 'VersatileGPRSScadaTest', 'VersatileGPRSScada8881', 'VersatileWD')
Get-Service -Name $serviceNames -ErrorAction SilentlyContinue |
  Select-Object Name, Status, StartType |
  Format-Table -AutoSize

Write-Host "--- Scheduled Tasks ---" -ForegroundColor Yellow
$taskNames = @(
  "ChennaiSCADA-Dashboard",
  "WindOps-EMQX",
  "WindOps-Backend",
  "WindOps-Dashboard",
  "WindOps-Sync8881",
  "WindOps-SyncF11",
  "WindOps MQTT Backend"
)
foreach ($name in $taskNames) {
  $task = Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
  if (-not $task) {
    Write-Host "  [MISSING] $name" -ForegroundColor Red
    continue
  }
  $info = $task | Get-ScheduledTaskInfo
  $color = if ($info.LastTaskResult -eq 0 -or $info.LastTaskResult -eq 267009) { "Green" } elseif ($info.LastTaskResult -eq 267011) { "Red" } else { "Yellow" }
  Write-Host "  [$($task.State)] $name" -ForegroundColor $color
  Write-Host "    Run: $($task.Actions.Execute) $($task.Actions.Arguments)"
  Write-Host "    Dir: $($task.Actions.WorkingDirectory)"
  Write-Host "    Last: $($info.LastRunTime)  Result: $($info.LastTaskResult)"
}

Write-Host "`n--- Required Artifacts ---" -ForegroundColor Yellow
$artifacts = @(
  "$Root\backend\dist\index.js",
  "$Root\backend\.env",
  "$Root\windflow-vision-main\dist\client",
  "$Root\windflow-vision-main\node_modules\vite\bin\vite.js",
  "$Root\tools\node-v20.19.0-win-x64\node.exe"
)
foreach ($path in $artifacts) {
  $ok = Test-Path $path
  $label = if ($ok) { "[OK]" } else { "[MISSING]" }
  $color = if ($ok) { "Green" } else { "Red" }
  Write-Host "  $label $path" -ForegroundColor $color
}


$dbFile = "$Root\backend\data\windops.db"
if (Test-Path "$Root\backend\.env") {
  $usesSqlite = Select-String -Path "$Root\backend\.env" -Pattern '^DATABASE_URL=(file:|sqlite:)' -Quiet
  if ($usesSqlite) {
    $ok = Test-Path $dbFile
    $label = if ($ok) { "[OK]" } else { "[MISSING]" }
    $color = if ($ok) { "Green" } else { "Red" }
    Write-Host "  $label $dbFile (SQLite)" -ForegroundColor $color
  }
}

Write-Host "`n--- ChennaiSCADA Services ---" -ForegroundColor Yellow
foreach ($svc in @("VersatileGPRSScadaTest", "VersatileGPRSScada8881", "VersatileWD")) {
  $s = Get-Service -Name $svc -ErrorAction SilentlyContinue
  if ($s) { Write-Host "  $($s.Name): $($s.Status) ($($s.StartType))" -ForegroundColor Green }
  else { Write-Host "  ${svc}: MISSING" -ForegroundColor Red }
}

Write-Host "`n--- Legacy SCADA Dashboard ---" -ForegroundColor Yellow
$dashTask = Get-ScheduledTask -TaskName "ChennaiSCADA-Dashboard" -ErrorAction SilentlyContinue
if ($dashTask) {
  Write-Host "  ChennaiSCADA-Dashboard: $($dashTask.State) enabled=$($dashTask.Settings.Enabled)" -ForegroundColor Green
} else {
  Write-Host "  ChennaiSCADA-Dashboard: MISSING" -ForegroundColor Red
}
$dashUp = Test-PortListening 8080
Write-Host "  :8080 PHP dashboard: $(if ($dashUp) { 'UP' } else { 'DOWN' })" -ForegroundColor $(if ($dashUp) { 'Green' } else { 'Red' })

Write-Host "`n--- Legacy SCADA Sync ---" -ForegroundColor Yellow
Write-Host "  Sync tasks require MySQL user vscada on va_master/va_powercon." -ForegroundColor DarkGray
Write-Host "  Fix with: node backend/scripts/grant-vscada-mysql.mjs" -ForegroundColor DarkGray

Write-Host "`n--- Listening Ports ---" -ForegroundColor Yellow
$ports = @(3306, 8080, 1883, 8883, 3001, 4173, 8881, 8888)
foreach ($port in $ports) {
  $up = Test-PortListening $port
  $label = if ($up) { "UP" } else { "DOWN" }
  $color = if ($up) { "Green" } else { "DarkGray" }
  Write-Host "  $label  :$port" -ForegroundColor $color
}

Write-Host "`n--- API Health ---" -ForegroundColor Yellow
try {
  $health = Invoke-RestMethod -Uri "http://127.0.0.1:3001/health" -TimeoutSec 5
  Write-Host "  Backend /health: $($health.ok)" -ForegroundColor Green
} catch {
  Write-Host "  Backend /health: FAILED ($($_.Exception.Message))" -ForegroundColor Red
}

try {
  $dash = Invoke-WebRequest -Uri "http://127.0.0.1:4173" -TimeoutSec 5 -UseBasicParsing
  Write-Host "  Dashboard :4173: HTTP $($dash.StatusCode)" -ForegroundColor Green
} catch {
  Write-Host "  Dashboard :4173: FAILED ($($_.Exception.Message))" -ForegroundColor Red
}

Write-Host "`n--- Firewall (inbound) ---" -ForegroundColor Yellow
foreach ($port in @(1883, 8883, 3001, 4173)) {
  $rules = Get-NetFirewallRule -ErrorAction SilentlyContinue |
    Where-Object { $_.Enabled -eq "True" -and $_.Direction -eq "Inbound" } |
    Get-NetFirewallPortFilter -ErrorAction SilentlyContinue |
    Where-Object { $_.LocalPort -eq $port }
  if ($rules) {
    Write-Host "  :$port allowed" -ForegroundColor Green
  } else {
    Write-Host "  :$port no rule" -ForegroundColor Yellow
  }
}

Write-Host "`nAudit complete." -ForegroundColor Cyan


