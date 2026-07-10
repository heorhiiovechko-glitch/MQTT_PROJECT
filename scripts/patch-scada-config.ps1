# Patches ChennaiSCADA service *.exe.config (MySQL, log dirs, TCP ports).
# Usage: powershell -File scripts/patch-scada-config.ps1 -ConfigFile scripts/windops.config.json

param(
    [string]$ConfigFile = "",
    [string]$ChennaiScadaDir = "",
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
$scadaDir = if ($ChennaiScadaDir) { $ChennaiScadaDir } else { $cfg.paths.chennaiScadaDir }

if (-not (Test-Path $scadaDir)) {
    Write-Warning "ChennaiSCADA not found at $scadaDir - skipping SCADA config patch"
    exit 0
}

$connStr = Get-MySqlConnectionString -MysqlCfg $cfg.mysql

$serviceMap = @{
    "ChennaiSCADA_8888.exe.config" = @{
        LogDir = $cfg.logs.chennaiScada8888
        ListenPort = $cfg.ports.tcp8888
    }
    "ChennaiSCADA_8881.exe.config" = @{
        LogDir = $cfg.logs.chennaiScada8881
        ListenPort = $cfg.ports.tcp8881
    }
    "ChennaiSCADA_Watchdog.exe.config" = @{
        LogDir = $cfg.logs.chennaiScadaWatchdog
    }
    "ChennaiSCADA_Admin.exe.config" = @{
        LogDir = "C:\ProgramData\ChennaiSCADA\Logs\Admin"
    }
}

foreach ($logDir in @($cfg.logs.chennaiScada8888, $cfg.logs.chennaiScada8881, $cfg.logs.chennaiScadaWatchdog)) {
    if ($logDir -and -not $WhatIf) {
        New-Item -ItemType Directory -Force -Path $logDir | Out-Null
    }
}

foreach ($fileName in $serviceMap.Keys) {
    $configPath = Join-Path $scadaDir $fileName
    if (-not (Test-Path $configPath)) {
        Write-Warning "Missing $configPath"
        continue
    }

    [xml]$xml = Get-Content $configPath
    Set-AppSetting -XmlDoc $xml -Key "ChennaiSCADA.MasterDb" -Value $connStr | Out-Null
    $map = $serviceMap[$fileName]
    if ($map.LogDir) {
        Set-AppSetting -XmlDoc $xml -Key "ChennaiSCADA.LogDir" -Value $map.LogDir | Out-Null
    }
    if ($map.ListenPort) {
        Set-AppSetting -XmlDoc $xml -Key "ChennaiSCADA.ListenPort" -Value ([string]$map.ListenPort) | Out-Null
    }

    if ($WhatIf) {
        Write-Host "[WhatIf] Would patch $configPath" -ForegroundColor Yellow
    } else {
        $xml.Save($configPath)
        Write-Host "[OK] Patched $fileName" -ForegroundColor Green
    }
}

Write-Host "ChennaiSCADA config patch complete." -ForegroundColor Cyan
