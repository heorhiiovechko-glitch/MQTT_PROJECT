<#
  package-client-setup.ps1
  Assembles ChennaiSCADA client deployment release:

    commands/    - all PowerShell install commands (single folder)
    database/    - shared SQL scripts
    File_8888/   - payload only (TCP 8888 + watchdog binaries)
    File_8881/   - payload only (TCP 8881 binaries)
    File_5000/   - payload only (PHP + SCADA dashboard)
    INSTALLATION_GUIDE.md

  Usage:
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
$SetupDir  = Join-Path $ScriptDir "client-setup"

function Copy-Tree([string]$src, [string]$dst) {
    if (-not (Test-Path $src)) { throw "Source not found: $src" }
    New-Item -ItemType Directory -Force -Path $dst | Out-Null
    Copy-Item (Join-Path $src "*") $dst -Recurse -Force
}

function Publish-Folder([string]$src, [string]$dst, [string]$label) {
    if (-not (Test-Path $src)) { throw "$label source not found: $src" }
    if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
    Copy-Tree $src $dst
    Write-Host "Published $label -> $dst" -ForegroundColor Green
}

function New-PayloadPackage([string]$name, [string]$payloadSrc, [string]$readmeBody) {
    $pkg = Join-Path $ReleaseRoot $name
    $payload = Join-Path $pkg "payload"
    if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $payload | Out-Null
    Copy-Tree $payloadSrc $payload
    if ($name -match '888') {
        Copy-Item $LicenseSource (Join-Path $payload "License.vlic") -Force
    }
    $readme = @"
# $name

$readmeBody

Binaries only. Run install commands from ``..\commands\``.

See ``..\INSTALLATION_GUIDE.md`` for the full installation guide.
"@
    Set-Content -Path (Join-Path $pkg "README.md") -Value $readme -Encoding UTF8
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

Publish-Folder (Join-Path $SetupDir "commands") (Join-Path $ReleaseRoot "commands") "commands"
Publish-Folder (Join-Path $SetupDir "database") (Join-Path $ReleaseRoot "database") "database"
foreach ($doc in @("README.md", "INSTALLATION_GUIDE.md", "MIGRATION_GUIDE.md")) {
    $src = Join-Path $SetupDir $doc
    if (Test-Path $src) {
        Copy-Item $src (Join-Path $ReleaseRoot $doc) -Force
        Write-Host "Published $doc" -ForegroundColor Green
    }
}
$docx = Join-Path $SetupDir "INSTALLATION_GUIDE.docx"
if (Test-Path $docx) {
    Copy-Item $docx (Join-Path $ReleaseRoot "INSTALLATION_GUIDE.docx") -Force
    Write-Host "Published INSTALLATION_GUIDE.docx" -ForegroundColor Green
}

Write-Host "`n=== Packaging payloads ===" -ForegroundColor Cyan
New-PayloadPackage "File_8888" (Join-Path $BuildRoot "8888") @"
TCP listener (port 8888) + watchdog service binaries.
Install: ``cd ..\commands; .\Install-File_8888.ps1 -ServerIp <IP> -Start``
"@

New-PayloadPackage "File_8881" (Join-Path $BuildRoot "8881") @"
TCP listener (port 8881) binaries.
Install: ``cd ..\commands; .\Install-File_8881.ps1 -ServerIp <IP> -Start``
"@

$pkg5000Payload = Join-Path $ReleaseRoot "File_5000\payload"
if (Test-Path (Join-Path $ReleaseRoot "File_5000")) { Remove-Item (Join-Path $ReleaseRoot "File_5000") -Recurse -Force }
New-Item -ItemType Directory -Force -Path (Join-Path $pkg5000Payload "php") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $pkg5000Payload "scada") | Out-Null
Copy-Tree $PhpSource (Join-Path $pkg5000Payload "php")
Copy-Tree $ScadaSource (Join-Path $pkg5000Payload "scada")
Set-Content -Path (Join-Path $ReleaseRoot "File_5000\README.md") -Encoding UTF8 -Value @"
# File_5000

PHP SCADA web dashboard (port 5000) payload.

Install: ``cd ..\commands; .\Install-File_5000.ps1 -Start``

See ``..\INSTALLATION_GUIDE.md``.
"@

if ($Zip) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    foreach ($name in @("commands","database","File_8888","File_8881","File_5000")) {
        $folder = Join-Path $ReleaseRoot $name
        $zipPath = Join-Path $ReleaseRoot "$name.zip"
        if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
        [System.IO.Compression.ZipFile]::CreateFromDirectory($folder, $zipPath)
        $sizeMb = [math]::Round((Get-Item $zipPath).Length / 1MB, 1)
        Write-Host "Created $zipPath ($sizeMb MB)" -ForegroundColor Green
    }
    foreach ($guide in @("INSTALLATION_GUIDE.md", "MIGRATION_GUIDE.md", "README.md")) {
        $guidePath = Join-Path $ReleaseRoot $guide
        if (Test-Path $guidePath) {
            $guideZip = Join-Path $ReleaseRoot ($guide -replace '\.md$','.zip')
            Compress-Archive -Path $guidePath -DestinationPath $guideZip -Force
            Write-Host "Created $guideZip" -ForegroundColor Green
        }
    }
    if (Test-Path (Join-Path $ReleaseRoot "INSTALLATION_PROCEDURE.md")) {
        Remove-Item (Join-Path $ReleaseRoot "INSTALLATION_PROCEDURE.md") -Force
    }
    if (Test-Path (Join-Path $ReleaseRoot "INSTALLATION_PROCEDURE.zip")) {
        Remove-Item (Join-Path $ReleaseRoot "INSTALLATION_PROCEDURE.zip") -Force
    }
}

Write-Host "`nPACKAGING COMPLETE -> $ReleaseRoot" -ForegroundColor Green
Get-ChildItem $ReleaseRoot | Format-Table Name, Length, LastWriteTime
