<#
  Export ChennaiSCADA data from the OLD production server.
  Creates a deployment package you can copy to a new server.

  Run on the OLD server (Administrator PowerShell):
    .\Export-ScadaDeployment.ps1 -PromptForPassword
    .\Export-ScadaDeployment.ps1 -OutputDir "D:\ChennaiSCADA_Export" -Zip -PromptForPassword

  Copy the output folder (or .zip) plus the release\ folder to the NEW server.
  On the NEW server run:
    .\Deploy-FromExport.ps1 -DeploymentPath "D:\ChennaiSCADA_Export" -ServerIp <NEW_IP> -Start
#>
[CmdletBinding()]
param(
    [string]$OutputDir = "",
    [string]$SqlMasterDb = "va_master",
    [string]$RootUser = "root",
    [string]$RootPassword = "",
    [string]$SqlUser = "",
    [string]$SqlPass = "",
    [switch]$PromptForPassword,
    [switch]$IncludeCustomerDbs,
    [switch]$SkipCustomerDbs,
    [switch]$Zip
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "lib\scada-mysql.ps1")

if (-not $IncludeCustomerDbs -and -not $SkipCustomerDbs) { $IncludeCustomerDbs = $true }

$stamp = Get-Date -Format "yyyyMMdd_HHmm"
if (-not $OutputDir) {
    $OutputDir = Join-Path "C:\ScadaDeployment" "ChennaiSCADA_Export_$stamp"
}
$dbOut = Join-Path $OutputDir "database"
New-Item -ItemType Directory -Force -Path $dbOut | Out-Null

Write-Host "=== Export ChennaiSCADA deployment package ===" -ForegroundColor Cyan
Write-Host "Output: $OutputDir" -ForegroundColor DarkGray

$state = Get-VaMasterState -SqlMasterDb $SqlMasterDb -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword
if (-not $state.DbExists) {
    throw "Database '$SqlMasterDb' not found on this server. Is this the old production server?"
}
if ($state.DeviceCount -eq 0) {
    Write-Warning "va_master exists but device_register has 0 rows. Export may be incomplete."
}

$vaMasterFile = Join-Path $dbOut "$SqlMasterDb.sql"
Write-Host "Exporting $SqlMasterDb..." -ForegroundColor Yellow
Export-MySqlDatabase -Database $SqlMasterDb -OutFile $vaMasterFile `
    -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
$vaSizeMb = [math]::Round((Get-Item -LiteralPath $vaMasterFile).Length / 1MB, 2)
Write-Host "[OK] $SqlMasterDb ($vaSizeMb MB)" -ForegroundColor Green

$customerDbs = @()
if ($IncludeCustomerDbs) {
    $customerDbs = @(Get-CustomerDatabaseNames -SqlMasterDb $SqlMasterDb `
        -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)
    foreach ($db in $customerDbs) {
        $outFile = Join-Path $dbOut "$db.sql"
        Write-Host "Exporting customer DB $db..." -ForegroundColor Yellow
        try {
            Export-MySqlDatabase -Database $db -OutFile $outFile `
                -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
            $sizeMb = [math]::Round((Get-Item -LiteralPath $outFile).Length / 1MB, 2)
            Write-Host "[OK] $db ($sizeMb MB)" -ForegroundColor Green
        } catch {
            Write-Warning "Skipped $db : $($_.Exception.Message)"
        }
    }
}

$sourceIp = ""
try {
    $sourceIp = (Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
        Where-Object { $_.IPAddress -notlike '127.*' -and $_.PrefixOrigin -ne 'WellKnown' } |
        Select-Object -First 1 -ExpandProperty IPAddress)
} catch { $sourceIp = $env:COMPUTERNAME }

$install8881 = $false
foreach ($svc in @('VersatileGPRSScada8881', 'VersatileGPRSScadaTest')) {
    $s = Get-Service $svc -ErrorAction SilentlyContinue
    if ($s -and $svc -eq 'VersatileGPRSScada8881') { $install8881 = $true }
}

$manifest = [ordered]@{
    packageVersion   = "1"
    exportedAt       = (Get-Date).ToString("o")
    sourceHost       = $sourceIp
    sourceComputer   = $env:COMPUTERNAME
    sqlMasterDb      = $SqlMasterDb
    sqlServer        = "localhost"
    sqlPort          = "3306"
    sqlUser          = if ($SqlUser) { $SqlUser } else { "chennai_scada_app" }
    deviceCount      = $state.DeviceCount
    tableCount       = $state.TableCount
    customerDatabases = $customerDbs
    install8881      = $install8881
    files            = [ordered]@{
        vaMaster = "database/$SqlMasterDb.sql"
        customer = @($customerDbs | ForEach-Object { "database/$_.sql" })
    }
    deploySteps      = @(
        "Copy this folder and the release package (commands, database, File_*) to the new server as C:\Versatile_App\",
        "Copy this export folder to the new server (e.g. C:\Versatile_App\deployment\)",
        "cd C:\Versatile_App\commands",
        ".\Deploy-FromExport.ps1 -DeploymentPath C:\Versatile_App\deployment -ServerIp <NEW_SERVER_IP> -Start"
    )
}

$manifestPath = Join-Path $OutputDir "deployment.manifest.json"
$manifest | ConvertTo-Json -Depth 6 | Set-Content -Path $manifestPath -Encoding UTF8

$readme = @"
ChennaiSCADA deployment export
==============================
Exported: $($manifest.exportedAt)
Source:   $($manifest.sourceHost) ($($manifest.sourceComputer))
Devices:  $($manifest.deviceCount)
Customer DBs: $($customerDbs -join ', ')

NEXT: Copy to NEW server
------------------------
1. Copy the entire release folder to C:\Versatile_App\ on the new server
2. Copy this export folder to C:\Versatile_App\deployment\
3. Open Administrator PowerShell:
     cd C:\Versatile_App\commands
     .\Deploy-FromExport.ps1 -DeploymentPath C:\Versatile_App\deployment -ServerIp <NEW_IP> -Start

See MIGRATION_GUIDE.md in the release package for full steps.
"@
Set-Content -Path (Join-Path $OutputDir "README_DEPLOY.txt") -Value $readme -Encoding UTF8

Write-Host ""
Write-Host "[OK] Deployment package created" -ForegroundColor Green
Write-Host "  Folder:   $OutputDir" -ForegroundColor Cyan
Write-Host "  Manifest: $manifestPath" -ForegroundColor Cyan
Write-Host "  va_master: $vaSizeMb MB, $($state.DeviceCount) devices" -ForegroundColor Cyan
if ($customerDbs.Count -gt 0) {
    Write-Host "  Customer DBs: $($customerDbs -join ', ')" -ForegroundColor Cyan
}

if ($Zip) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zipPath = "$OutputDir.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    [System.IO.Compression.ZipFile]::CreateFromDirectory($OutputDir, $zipPath)
    $zipMb = [math]::Round((Get-Item $zipPath).Length / 1MB, 1)
    Write-Host "  ZIP:      $zipPath ($zipMb MB)" -ForegroundColor Green
}

Write-Host ""
Write-Host "Copy this package to the new server, then run Deploy-FromExport.ps1" -ForegroundColor Yellow
