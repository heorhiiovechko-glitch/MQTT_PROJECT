<#
.SYNOPSIS
  Ensures the full ChennaiSCADA / WindOps stack starts automatically after reboot.

  Windows services (Automatic + failure recovery):
    - MySQL80
    - emqx
    - VersatileGPRSScadaTest (8888)
    - VersatileGPRSScada8881 (8881)
    - VersatileWD

  Scheduled tasks (AtStartup, SYSTEM, restart on failure):
    - ChennaiSCADA-Dashboard  (PHP SCADA :8080)
    - WindOps-EMQX            (MQTT :1883 / :8883)
    - WindOps-Backend         (Node API :3001)
    - WindOps-Dashboard       (Vite preview :4173)
    - WindOps-Sync8881 / WindOps-SyncF11 (optional sync workers)

  Run elevated: powershell -ExecutionPolicy Bypass -File D:\MQTT\scripts\install-autostart-all.ps1
#>
#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$RepoRoot = "D:\MQTT",
    [string]$ScadaRoot = "D:\Scada",
    [int]$DashboardPort = 8080
)
$ErrorActionPreference = "Stop"

function Write-Step([string]$Message) {
    Write-Host "`n=== $Message ===" -ForegroundColor Cyan
}

function Set-ServiceAutoRecovery {
    param([string]$Name)
    $svc = Get-Service -Name $Name -ErrorAction SilentlyContinue
    if (-not $svc) {
        Write-Host "  [SKIP] Service not found: $Name" -ForegroundColor Yellow
        return $false
    }
    sc.exe config $Name start= auto | Out-Null
    sc.exe failure $Name reset= 86400 actions= restart/5000/restart/5000/restart/5000 | Out-Null
    sc.exe failureflag $Name 1 | Out-Null
    Write-Host "  [OK] $Name -> Automatic + auto-recovery" -ForegroundColor Green
    return $true
}

function Ensure-ServiceRunning {
    param([string]$Name)
    $svc = Get-Service -Name $Name -ErrorAction SilentlyContinue
    if (-not $svc) { return }
    if ($svc.Status -ne 'Running') {
        Start-Service -Name $Name -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 2
    }
    $svc.Refresh()
    Write-Host "  $($svc.Name): $($svc.Status)" -ForegroundColor $(if ($svc.Status -eq 'Running') { 'Green' } else { 'Red' })
}

function Register-DelayedStartupTask {
    param(
        [string]$Name,
        [string]$Execute,
        [string]$Arguments,
        [string]$WorkingDirectory = $RepoRoot,
        [string]$Description,
        [int]$DelaySeconds = 30
    )

    $action = New-ScheduledTaskAction -Execute $Execute -Argument $Arguments -WorkingDirectory $WorkingDirectory
    $trigger = New-ScheduledTaskTrigger -AtStartup
    $trigger.Delay = "PT${DelaySeconds}S"
    $settings = New-ScheduledTaskSettingsSet `
        -AllowStartIfOnBatteries `
        -DontStopIfGoingOnBatteries `
        -StartWhenAvailable `
        -RestartCount 999 `
        -RestartInterval (New-TimeSpan -Minutes 1) `
        -MultipleInstances IgnoreNew
    $settings.ExecutionTimeLimit = "PT0S"
    $principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest

    Register-ScheduledTask `
        -TaskName $Name `
        -Action $action `
        -Trigger $trigger `
        -Settings $settings `
        -Principal $principal `
        -Description $Description `
        -Force | Out-Null

    Enable-ScheduledTask -TaskName $Name | Out-Null
    Write-Host "  [OK] Task $Name (startup +${DelaySeconds}s, enabled)" -ForegroundColor Green
}

Write-Step "Windows services"
$serviceNames = @(
    'MySQL80',
    'emqx',
    'VersatileGPRSScadaTest',
    'VersatileGPRSScada8881',
    'VersatileWD'
)
foreach ($name in $serviceNames) {
    Set-ServiceAutoRecovery -Name $name | Out-Null
}

if (Get-Service MySQL80 -ErrorAction SilentlyContinue) {
    sc.exe config VersatileGPRSScadaTest depend= MySQL80 | Out-Null
    sc.exe config VersatileGPRSScada8881 depend= MySQL80 | Out-Null
    Write-Host "  [OK] TCP listeners depend on MySQL80" -ForegroundColor Green
}
if (Get-Service VersatileGPRSScadaTest -ErrorAction SilentlyContinue) {
    sc.exe config VersatileWD depend= VersatileGPRSScadaTest | Out-Null
    Write-Host "  [OK] Watchdog depends on VersatileGPRSScadaTest" -ForegroundColor Green
}

Write-Step "Start Windows services now"
foreach ($name in $serviceNames) {
    Ensure-ServiceRunning -Name $name
}

Write-Step "WindOps scheduled tasks"
$installStartup = Join-Path $RepoRoot "backend\scripts\install-startup.ps1"
if (Test-Path $installStartup) {
    & $installStartup -RepoRoot $RepoRoot
} else {
    Write-Host "  [WARN] Missing $installStartup" -ForegroundColor Yellow
}

Write-Step "ChennaiSCADA PHP dashboard (:8080)"
$dashboardScript = Join-Path $RepoRoot "backend\scripts\start-scada-dashboard.cmd"
if (-not (Test-Path $dashboardScript)) {
    throw "Missing dashboard startup script: $dashboardScript"
}
if (-not (Test-Path $ScadaRoot)) {
    throw "Missing SCADA root: $ScadaRoot"
}

$ruleName = "ChennaiSCADA Dashboard $DashboardPort"
if (-not (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $DashboardPort -Action Allow | Out-Null
    Write-Host "  [OK] Firewall rule created for TCP $DashboardPort" -ForegroundColor Green
}

Register-DelayedStartupTask `
    -Name "ChennaiSCADA-Dashboard" `
    -Execute "cmd.exe" `
    -Arguments "/c `"$dashboardScript`"" `
    -WorkingDirectory $RepoRoot `
    -Description "Legacy SCADA PHP dashboard on 0.0.0.0:$DashboardPort" `
    -DelaySeconds 45

Write-Step "Enable all startup tasks"
$taskNames = @(
    'ChennaiSCADA-Dashboard',
    'WindOps-EMQX',
    'WindOps-Backend',
    'WindOps-Dashboard',
    'WindOps-Sync8881',
    'WindOps-SyncF11'
)
foreach ($taskName in $taskNames) {
    $task = Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
    if (-not $task) {
        Write-Host "  [SKIP] Task not found: $taskName" -ForegroundColor Yellow
        continue
    }
    Enable-ScheduledTask -TaskName $taskName | Out-Null
    Write-Host "  [OK] Enabled $taskName ($($task.State))" -ForegroundColor Green
}

Write-Step "Start application layer now (if ports are down)"
function Test-Port([int]$Port) {
    return [bool](Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue)
}

if (-not (Test-Port $DashboardPort)) {
    Start-ScheduledTask -TaskName 'ChennaiSCADA-Dashboard' -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 3
}
if (-not (Test-Port 1883)) {
    Start-ScheduledTask -TaskName 'WindOps-EMQX' -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 5
}
if (-not (Test-Port 3001)) {
    Start-ScheduledTask -TaskName 'WindOps-Backend' -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 5
}
if (-not (Test-Port 4173)) {
    Start-ScheduledTask -TaskName 'WindOps-Dashboard' -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 5
}

Write-Step "Autostart summary"
Write-Host "Services:" -ForegroundColor Yellow
Get-Service -Name $serviceNames -ErrorAction SilentlyContinue |
    Select-Object Name, Status, StartType |
    Format-Table -AutoSize

Write-Host "Scheduled tasks:" -ForegroundColor Yellow
foreach ($taskName in $taskNames) {
    $task = Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
    if ($task) {
        $info = $task | Get-ScheduledTaskInfo
        Write-Host ("  {0,-24} {1,-8} enabled={2} lastResult={3}" -f $taskName, $task.State, $task.Settings.Enabled, $info.LastTaskResult)
    }
}

Write-Host "`nListening ports:" -ForegroundColor Yellow
foreach ($port in @(3306, 8080, 8888, 8881, 1883, 8883, 3001, 4173)) {
    $up = Test-Port $port
    Write-Host ("  {0,-6} {1}" -f (":$port"), $(if ($up) { 'UP' } else { 'DOWN' })) -ForegroundColor $(if ($up) { 'Green' } else { 'Red' })
}

Write-Host "`nAUTO-START INSTALL COMPLETE" -ForegroundColor Green
Write-Host "All listed services and tasks are configured to start after system reboot." -ForegroundColor Green
