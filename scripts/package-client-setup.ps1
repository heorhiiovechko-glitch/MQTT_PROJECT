<#
  package-client-setup.ps1
  Assembles three client deployment bundles for 64-bit Windows Server production:

    File_8888  - TCP device listener (port 8888) + Watchdog service
    File_8881  - TCP device listener (port 8881)
    File_5000  - PHP SCADA web dashboard (port 5000)

  Each bundle is a self-contained folder (and optional ZIP) with payload,
  Install script, README, and SQL prerequisites.

  Usage (elevated not required for packaging):
    powershell -File D:\MQTT\scripts\package-client-setup.ps1
    powershell -File D:\MQTT\scripts\package-client-setup.ps1 -Build -Zip
#>
[CmdletBinding()]
param(
    [string]$RepoRoot      = "D:\MQTT",
    [string]$BuildRoot     = "C:\WindOps\build\ChennaiSCADA",
    [string]$LicenseSource = "C:\WindOps\staging\ChennaiSCADA\8888\License.vlic",
    [string]$PhpSource     = "C:\WindOps\tools\php",
    [string]$ScadaSource   = "D:\Scada",
    [string]$ReleaseRoot   = "D:\MQTT\release",
    [switch]$Build,
    [switch]$Zip
)
$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

function Copy-Tree([string]$src, [string]$dst) {
    if (-not (Test-Path $src)) { throw "Source not found: $src" }
    New-Item -ItemType Directory -Force -Path $dst | Out-Null
    Copy-Item (Join-Path $src "*") $dst -Recurse -Force
}

function New-PackageReadme([string]$path, [string]$title, [string]$body) {
    $content = @"
# $title

$body

See **INSTALLATION_PROCEDURE.md** in the release root for full prerequisites and verification steps.

## Quick install (Administrator PowerShell)

``````powershell
cd `$PSScriptRoot
.\Install-$title.ps1 -ServerIp <YOUR_SERVER_IP> -Start
``````

Replace `<YOUR_SERVER_IP>` with the server's public or LAN IPv4 address that field devices will connect to.

## Default MySQL settings (change if needed)

| Setting | Default |
|---------|---------|
| Server | localhost |
| Port | 3306 |
| User | chennai_scada_app |
| Password | ChennaiSCADA_App_2026 |
| Master DB | va_master |

Example with custom credentials:

``````powershell
.\Install-$title.ps1 -ServerIp 192.168.1.100 -SqlUser myuser -SqlPass mypass -Start
``````
"@
    Set-Content -Path $path -Value $content -Encoding UTF8
}

if ($Build) {
    Write-Host "Building 64-bit ChennaiSCADA binaries..." -ForegroundColor Cyan
    & (Join-Path $ScriptDir "build-chennaiscada.ps1") -OutRoot $BuildRoot -Platform x64
}

if (-not (Test-Path (Join-Path $BuildRoot "8888"))) {
    throw "Build output missing. Run with -Build or execute build-chennaiscada.ps1 first."
}
if (-not (Test-Path $LicenseSource)) {
    throw "License.vlic not found: $LicenseSource"
}

New-Item -ItemType Directory -Force -Path $ReleaseRoot | Out-Null

# ---- File_8888 -------------------------------------------------------------------------------
Write-Host "`n=== Packaging File_8888 ===" -ForegroundColor Cyan
$pkg8888 = Join-Path $ReleaseRoot "File_8888"
$payload8888 = Join-Path $pkg8888 "payload"
if (Test-Path $pkg8888) { Remove-Item $pkg8888 -Recurse -Force }
New-Item -ItemType Directory -Force -Path $payload8888 | Out-Null
Copy-Tree $BuildRoot\8888 $payload8888
Copy-Item $LicenseSource (Join-Path $payload8888 "License.vlic") -Force
Copy-Item (Join-Path $ScriptDir "client-setup\Install-File_8888.ps1") (Join-Path $pkg8888 "Install-File_8888.ps1") -Force
New-Item -ItemType Directory -Force -Path (Join-Path $pkg8888 "sql") | Out-Null
Copy-Item (Join-Path $RepoRoot "scripts\provision-scada-users.sql") (Join-Path $pkg8888 "sql\provision-scada-users.sql") -Force
Copy-Item (Join-Path $RepoRoot "scripts\fix-scada-schema.sql") (Join-Path $pkg8888 "sql\fix-scada-schema.sql") -Force
New-PackageReadme (Join-Path $pkg8888 "README.md") "File_8888" @"
**ChennaiSCADA TCP Listener (port 8888) + Watchdog**

Installs:
- Windows service **VersatileGPRSScadaTest** (TCP 8888)
- Windows service **VersatileWD** (watchdog for 8888 listener)
- Firewall rule for inbound TCP 8888
- Device log folders under ``C:\inetpub\wwwroot\versatile_log\``

Requires: .NET Framework 4.8, MySQL 8.0 with ``va_master`` database.
"@

# ---- File_8881 -------------------------------------------------------------------------------
Write-Host "=== Packaging File_8881 ===" -ForegroundColor Cyan
$pkg8881 = Join-Path $ReleaseRoot "File_8881"
$payload8881 = Join-Path $pkg8881 "payload"
if (Test-Path $pkg8881) { Remove-Item $pkg8881 -Recurse -Force }
New-Item -ItemType Directory -Force -Path $payload8881 | Out-Null
Copy-Tree $BuildRoot\8881 $payload8881
Copy-Item $LicenseSource (Join-Path $payload8881 "License.vlic") -Force
Copy-Item (Join-Path $ScriptDir "client-setup\Install-File_8881.ps1") (Join-Path $pkg8881 "Install-File_8881.ps1") -Force
New-Item -ItemType Directory -Force -Path (Join-Path $pkg8881 "sql") | Out-Null
Copy-Item (Join-Path $RepoRoot "scripts\provision-scada-users.sql") (Join-Path $pkg8881 "sql\provision-scada-users.sql") -Force
Copy-Item (Join-Path $RepoRoot "scripts\fix-scada-schema.sql") (Join-Path $pkg8881 "sql\fix-scada-schema.sql") -Force
New-PackageReadme (Join-Path $pkg8881 "README.md") "File_8881" @"
**ChennaiSCADA TCP Listener (port 8881)**

Installs:
- Windows service **VersatileGPRSScada8881** (TCP 8881)
- Firewall rule for inbound TCP 8881
- Device log folders under ``C:\inetpub\wwwroot\versatile_log\``

Requires: .NET Framework 4.8, MySQL 8.0 with ``va_master`` database.
Can run on the same server as File_8888 or on a separate load-test server.
"@

# ---- File_5000 -------------------------------------------------------------------------------
Write-Host "=== Packaging File_5000 ===" -ForegroundColor Cyan
$pkg5000 = Join-Path $ReleaseRoot "File_5000"
$payload5000 = Join-Path $pkg5000 "payload"
if (Test-Path $pkg5000) { Remove-Item $pkg5000 -Recurse -Force }
New-Item -ItemType Directory -Force -Path (Join-Path $payload5000 "php") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $payload5000 "scada") | Out-Null
Copy-Tree $PhpSource (Join-Path $payload5000 "php")
Copy-Tree $ScadaSource (Join-Path $payload5000 "scada")
Copy-Item (Join-Path $ScriptDir "client-setup\Install-File_5000.ps1") (Join-Path $pkg5000 "Install-File_5000.ps1") -Force
New-Item -ItemType Directory -Force -Path (Join-Path $pkg5000 "sql") | Out-Null
Copy-Item (Join-Path $RepoRoot "scripts\provision-scada-users.sql") (Join-Path $pkg5000 "sql\provision-scada-users.sql") -Force
Copy-Item (Join-Path $RepoRoot "scripts\fix-scada-schema.sql") (Join-Path $pkg5000 "sql\fix-scada-schema.sql") -Force
New-PackageReadme (Join-Path $pkg5000 "README.md") "File_5000" @"
**ChennaiSCADA PHP Web Dashboard (port 5000)**

Installs:
- Portable PHP 8.x runtime to ``C:\Program Files\ChennaiSCADA\php``
- SCADA PHP application to ``D:\Scada`` (configurable)
- Scheduled task **ChennaiSCADA-Dashboard-5000** (auto-start at boot)
- Firewall rule for inbound TCP 5000

Requires: MySQL 8.0 with ``va_master`` + customer databases (``va_*``).
Default login after SQL provision: ``admin`` / ``Scada@2026``
"@

# ---- Master procedure doc --------------------------------------------------------------------
Copy-Item (Join-Path $ScriptDir "client-setup\INSTALLATION_PROCEDURE.md") (Join-Path $ReleaseRoot "INSTALLATION_PROCEDURE.md") -Force

# ---- Optional ZIP ----------------------------------------------------------------------------
if ($Zip) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    foreach ($name in @("File_8888","File_8881","File_5000")) {
        $folder = Join-Path $ReleaseRoot $name
        $zipPath = Join-Path $ReleaseRoot "$name.zip"
        if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
        [System.IO.Compression.ZipFile]::CreateFromDirectory($folder, $zipPath)
        $sizeMb = [math]::Round((Get-Item $zipPath).Length / 1MB, 1)
        Write-Host "Created $zipPath ($sizeMb MB)" -ForegroundColor Green
    }
    $procZip = Join-Path $ReleaseRoot "INSTALLATION_PROCEDURE.zip"
    if (Test-Path (Join-Path $ReleaseRoot "INSTALLATION_PROCEDURE.md")) {
        Compress-Archive -Path (Join-Path $ReleaseRoot "INSTALLATION_PROCEDURE.md") -DestinationPath $procZip -Force
    }
}

Write-Host "`nPACKAGING COMPLETE -> $ReleaseRoot" -ForegroundColor Green
Get-ChildItem $ReleaseRoot | Format-Table Name, Length, LastWriteTime
