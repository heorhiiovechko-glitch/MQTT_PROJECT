<#
.SYNOPSIS
  Clears a stale InstallShield "Setup is currently running" lock.

.DESCRIPTION
  The legacy Versatile ChennaiSCADA installers under
  Versatile 166ip Service\*\*_Setup\setup.exe use InstallShield, which allows
  only one instance at a time. This script stops orphaned setup/helper processes
  and removes common temp extract folders so a new run can proceed.

  Prefer scripts/install-chennaiscada.ps1 for production installs — it does not
  use InstallShield and is idempotent.

.EXAMPLE
  powershell -File D:\MQTT\scripts\fix-installshield-lock.ps1
#>
[CmdletBinding()]
param([switch]$Force)
$ErrorActionPreference = 'Continue'

$names = @(
    'setup', 'setup32', 'setup64', 'idriver', 'issetup', 'msiexec',
    '_isdel', 'install', 'installshield'
)

Write-Host 'Stopping InstallShield / MSI helper processes...' -ForegroundColor Cyan
$killed = @()
foreach ($proc in Get-Process -ErrorAction SilentlyContinue) {
    $match = $false
    foreach ($n in $names) {
        if ($proc.ProcessName -like "*$n*") { $match = $true; break }
    }
    if (-not $match) { continue }
    if ($proc.ProcessName -eq 'msiexec' -and -not $Force) {
        $cl = (Get-CimInstance Win32_Process -Filter "ProcessId=$($proc.Id)" -ErrorAction SilentlyContinue).CommandLine
        if ($cl -and $cl -notmatch 'InstallShield|ChennaiSCADA|VScada|Versatile') { continue }
    }
    try {
        Stop-Process -Id $proc.Id -Force -ErrorAction Stop
        $killed += "$($proc.ProcessName) (pid $($proc.Id))"
    } catch {
        Write-Warning "Could not stop $($proc.ProcessName) pid $($proc.Id): $_"
    }
}

if ($killed.Count) {
    Write-Host ('  stopped: ' + ($killed -join ', ')) -ForegroundColor Yellow
} else {
    Write-Host '  no setup processes found' -ForegroundColor DarkGray
}

Write-Host 'Removing InstallShield temp folders...' -ForegroundColor Cyan
$tempRoots = @($env:TEMP, $env:TMP) | Where-Object { $_ } | Select-Object -Unique
$removed = 0
foreach ($root in $tempRoots) {
    Get-ChildItem $root -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^_is|InstallShield|is-\w+' } |
        ForEach-Object {
            Remove-Item $_.FullName -Recurse -Force -ErrorAction SilentlyContinue
            $removed++
        }
}
Write-Host "  removed $removed temp folder(s)" -ForegroundColor DarkGray

Write-Host "`nChennaiSCADA services (production install path):" -ForegroundColor Cyan
Get-Service VersatileGPRSScadaTest, VersatileGPRSScada8881, VersatileWD -ErrorAction SilentlyContinue |
    Format-Table Name, Status, DisplayName -AutoSize

Write-Host @"

If the Setup dialog is still open: click Cancel, then re-run this script.
If the lock persists after cleanup: log off/reboot once, then use:

  powershell -File D:\MQTT\scripts\install-chennaiscada.ps1 -Start

Do NOT use the legacy *_Setup\setup.exe for this server — install-chennaiscada.ps1
is already validated here and manages services + config correctly.
"@ -ForegroundColor Green
