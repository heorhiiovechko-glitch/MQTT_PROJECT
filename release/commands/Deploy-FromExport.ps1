<#
  Deploy ChennaiSCADA on a NEW server from an export package created on the old server.

  Prerequisites on NEW server:
    - MySQL 8.0 installed and running
    - Release package at C:\Versatile_App\ (commands, database, File_*)
    - Export package from old server (folder or .zip)

  Usage:
    .\Deploy-FromExport.ps1 -DeploymentPath "C:\Versatile_App\deployment" -ServerIp 64.202.189.237 -Start
    .\Deploy-FromExport.ps1 -DeploymentPath "D:\ChennaiSCADA_Export.zip" -ServerIp 64.202.189.237 -RecreateUser -PromptForPassword -Start
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$DeploymentPath,
    [Parameter(Mandatory)][string]$ServerIp,
    [string]$SqlUser = "",
    [string]$SqlPass = "ChennaiSCADA_App_2026",
    [string]$SqlMasterDb = "va_master",
    [string]$RootUser = "root",
    [string]$RootPassword = "",
    [switch]$RecreateUser,
    [switch]$PromptForPassword,
    [switch]$SkipInstall,
    [switch]$Start
)
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
. (Join-Path $here "lib\scada-mysql.ps1")

function Expand-DeploymentPackage {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) {
        throw "Deployment path not found: $Path"
    }
    if ($Path -match '\.zip$') {
        $extractTo = Join-Path $env:TEMP "ChennaiSCADA_Deploy_$(Get-Date -Format 'yyyyMMddHHmmss')"
        New-Item -ItemType Directory -Force -Path $extractTo | Out-Null
        Expand-Archive -LiteralPath $Path -DestinationPath $extractTo -Force
        $manifest = Get-ChildItem -Path $extractTo -Recurse -Filter "deployment.manifest.json" | Select-Object -First 1
        if ($manifest) { return $manifest.Directory.FullName }
        return $extractTo
    }
    return (Resolve-Path $Path).Path
}

Write-Host "=== Deploy ChennaiSCADA from export package ===" -ForegroundColor Cyan

$deployRoot = Expand-DeploymentPackage -Path $DeploymentPath
$manifestPath = Join-Path $deployRoot "deployment.manifest.json"
if (-not (Test-Path $manifestPath)) {
    throw "deployment.manifest.json not found in $deployRoot. Run Export-ScadaDeployment.ps1 on the old server first."
}

$manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
Write-Host "Source server: $($manifest.sourceHost) (exported $($manifest.exportedAt))" -ForegroundColor DarkGray
Write-Host "Devices:       $($manifest.deviceCount)" -ForegroundColor DarkGray

if (-not $SqlUser) { $SqlUser = $manifest.sqlUser }
if (-not $PSBoundParameters.ContainsKey('RecreateUser')) { $RecreateUser = $true }
if (-not $SqlMasterDb) { $SqlMasterDb = $manifest.sqlMasterDb }

$vaMasterRel = $manifest.files.vaMaster
$vaMasterFile = Join-Path $deployRoot ($vaMasterRel -replace '/', '\')
if (-not (Test-Path -LiteralPath $vaMasterFile)) {
    $vaMasterFile = Join-Path $deployRoot "database\$SqlMasterDb.sql"
}
if (-not (Test-Path -LiteralPath $vaMasterFile)) {
    throw "va_master SQL file not found in deployment package."
}

$sizeMb = [math]::Round((Get-Item -LiteralPath $vaMasterFile).Length / 1MB, 2)
Write-Host "Import file:   $vaMasterFile ($sizeMb MB)" -ForegroundColor DarkGray

$newState = Get-VaMasterState -SqlMasterDb $SqlMasterDb -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword
if ($newState.DbExists -and $newState.DeviceCount -gt 0) {
    throw @"
STOP: This NEW server already has $SqlMasterDb with $($newState.DeviceCount) device(s).
Import would risk overwriting live data.

If the database is correct, skip import and install only:
  .\Install-All.ps1 -ServerIp $ServerIp -UseExistingDatabase -SqlUser <user> -SqlPass <pass> -Start

To replace everything (destructive):
  .\Configure-Database.ps1 -ImportFrom `"$vaMasterFile`" -FreshImport -ConfirmWipe -RecreateUser -PromptForPassword
"@
}

Write-Host ""
Write-Host "Step 1/3: Import va_master..." -ForegroundColor Cyan
& (Join-Path $here "Configure-Database.ps1") -ImportFrom $vaMasterFile `
    -SqlMasterDb $SqlMasterDb -SqlUser $SqlUser -SqlPass $SqlPass `
    -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword `
    -RecreateUser:$RecreateUser -SaveConfig

$customerDbs = @()
if ($manifest.customerDatabases) {
    $customerDbs = @($manifest.customerDatabases)
}
if ($customerDbs.Count -gt 0) {
    Write-Host ""
    Write-Host "Step 2/3: Import customer databases..." -ForegroundColor Cyan
    foreach ($db in $customerDbs) {
        $sqlFile = Join-Path $deployRoot "database\$db.sql"
        if (-not (Test-Path -LiteralPath $sqlFile)) {
            Write-Warning "Missing $sqlFile - skipping $db"
            continue
        }
        $exists = 0
        try {
            $exists = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='$db';" `
                -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)
        } catch { }
        if ($exists -eq 1) {
            $tables = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$db';" `
                -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)
            if ($tables -gt 0) {
                Write-Host "[SKIP] $db already exists ($tables tables)" -ForegroundColor DarkGray
                continue
            }
        }
        & (Join-Path $here "Import-CustomerDb.ps1") -SqlFile $sqlFile -Database $db `
            -RootUser $RootUser -RootPassword $RootPassword -PromptForPassword:$PromptForPassword
    }
} else {
    Write-Host ""
    Write-Host "Step 2/3: No customer databases in package" -ForegroundColor DarkGray
}

if ($SkipInstall) {
    Write-Host ""
    Write-Host "[OK] Database import complete (install skipped)" -ForegroundColor Green
    return
}

Write-Host ""
Write-Host "Step 3/3: Install services..." -ForegroundColor Cyan
$installArgs = @{
    ServerIp              = $ServerIp
    SqlUser               = $SqlUser
    SqlPass               = $SqlPass
    UseExistingDatabase   = $true
}
if ($Start) { $installArgs.Start = $true }
if ($manifest.install8881) { $installArgs.Install8881 = $true }

& (Join-Path $here "Install-All.ps1") @installArgs

Write-Host ""
Write-Host "=== DEPLOYMENT COMPLETE ===" -ForegroundColor Green
Write-Host "Migrated from $($manifest.sourceHost) -> $ServerIp" -ForegroundColor Cyan
Write-Host "Dashboard: http://${ServerIp}:5000/index.php" -ForegroundColor Cyan
