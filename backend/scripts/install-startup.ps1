# Registers WindOps Windows scheduled tasks for reboot survival.
# Run as Administrator: powershell -ExecutionPolicy Bypass -File backend\scripts\install-startup.ps1

#Requires -RunAsAdministrator
param(
    [string]$RepoRoot = ""
)

$ErrorActionPreference = "Stop"

if (-not $RepoRoot) {
    $RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
}

$Root = $RepoRoot
$Backend = Join-Path $Root "backend"
$Dashboard = Join-Path $Root "windflow-vision-main"
$Node = Join-Path $Root "tools\node-v20.19.0-win-x64\node.exe"
if (-not (Test-Path $Node)) {
    $Node = (Get-Command node -ErrorAction Stop).Source
}

function New-WindOpsTaskSettings {
    param([string]$InstancePolicy = "IgnoreNew")
    $settings = New-ScheduledTaskSettingsSet `
        -AllowStartIfOnBatteries `
        -DontStopIfGoingOnBatteries `
        -StartWhenAvailable `
        -RestartCount 999 `
        -RestartInterval (New-TimeSpan -Minutes 1) `
        -MultipleInstances $InstancePolicy
    $settings.ExecutionTimeLimit = "PT0S"
    return $settings
}

function Register-WindOpsTask {
    param(
        [string]$Name,
        [string]$Execute,
        [string]$Arguments,
        [string]$WorkingDirectory,
        [string]$Description,
        [int]$DelaySeconds = 30
    )

    $action = New-ScheduledTaskAction -Execute $Execute -Argument $Arguments -WorkingDirectory $WorkingDirectory
    $trigger = New-ScheduledTaskTrigger -AtStartup
    $trigger.Delay = "PT${DelaySeconds}S"
    $principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest
    $settings = New-WindOpsTaskSettings

    Register-ScheduledTask `
        -TaskName $Name `
        -Action $action `
        -Trigger $trigger `
        -Settings $settings `
        -Principal $principal `
        -Description $Description `
        -Force | Out-Null

    Write-Host "Registered: $Name (startup +${DelaySeconds}s)" -ForegroundColor Green
}

Write-Host "=== WindOps Startup Installer ===" -ForegroundColor Cyan
Write-Host "Root: $Root"

New-Item -ItemType Directory -Force -Path (Join-Path $Backend "logs") | Out-Null

$legacy = Get-ScheduledTask -TaskName "WindOps MQTT Backend" -ErrorAction SilentlyContinue
if ($legacy) {
    Unregister-ScheduledTask -TaskName "WindOps MQTT Backend" -Confirm:$false
    Write-Host "Removed legacy task: WindOps MQTT Backend" -ForegroundColor Yellow
}

$startEmqx = Join-Path $Backend "scripts\start-emqx.cmd"
$startBackend = Join-Path $Backend "scripts\start-backend.cmd"
$startDashboard = Join-Path $Backend "scripts\start-dashboard.cmd"

Register-WindOpsTask `
    -Name "WindOps-EMQX" `
    -Execute "cmd.exe" `
    -Arguments "/c `"$startEmqx`"" `
    -WorkingDirectory $Root `
    -Description "EMQX MQTT broker (TLS :8883)" `
    -DelaySeconds 20

Register-WindOpsTask `
    -Name "WindOps-Backend" `
    -Execute "cmd.exe" `
    -Arguments "/c `"$startBackend`"" `
    -WorkingDirectory $Backend `
    -Description "WindOps MQTT ingestion + REST API (:3001)" `
    -DelaySeconds 30

Register-WindOpsTask `
    -Name "WindOps-Dashboard" `
    -Execute "cmd.exe" `
    -Arguments "/c `"$startDashboard`"" `
    -WorkingDirectory $Dashboard `
    -Description "WindOps React dashboard (Vite preview :4173)" `
    -DelaySeconds 60

$sync8881 = Join-Path $Backend "scripts\sync-8881-channel-timestamps.mjs"
$syncF11 = Join-Path $Backend "scripts\sync-device-data-f11.mjs"
if (Test-Path $sync8881) {
    Register-WindOpsTask `
        -Name "WindOps-Sync8881" `
        -Execute $Node `
        -Arguments "`"$sync8881`" --watch" `
        -WorkingDirectory $Backend `
        -Description "Sync legacy 8881 channel timestamps into va_powercon" `
        -DelaySeconds 90
}
if (Test-Path $syncF11) {
    Register-WindOpsTask `
        -Name "WindOps-SyncF11" `
        -Execute $Node `
        -Arguments "`"$syncF11`" --watch" `
        -WorkingDirectory $Backend `
        -Description "Sync device_register packets into device_data_f11" `
        -DelaySeconds 90
}

Write-Host "`nStartup tasks registered for $Root" -ForegroundColor Cyan
