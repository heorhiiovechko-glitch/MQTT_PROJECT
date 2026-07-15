<#
  Full ChennaiSCADA install orchestrator.
  Run elevated (Administrator) from the commands folder.

  EXISTING database on server (safe):
    .\Install-All.ps1 -ServerIp 64.202.189.237 -UseExistingDatabase -SqlUser vscada -SqlPass their_pass -Start

  NEW server (import backup first):
    .\Configure-Database.ps1 -ImportFrom "C:\scada\va_master.sql" -RecreateUser -PromptForPassword
    .\Install-All.ps1 -ServerIp 64.202.189.237 -UseExistingDatabase -SqlUser chennai_scada_app -SqlPass ChennaiSCADA_App_2026 -Start
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ServerIp,
    [string]$VaMasterSqlFile = "",
    [string]$ReleaseRoot = "",
    [string]$SqlServer = "localhost",
    [string]$SqlPort = "3306",
    [string]$SqlUser = "chennai_scada_app",
    [string]$SqlPass = "ChennaiSCADA_App_2026",
    [switch]$UseExistingDatabase,
    [switch]$Install8881,
    [switch]$FreshImport,
    [switch]$ConfirmWipe,
    [switch]$SkipDatabase,
    [switch]$Start
)
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
. (Join-Path $here "lib\scada-mysql.ps1")
if (-not $ReleaseRoot) { $ReleaseRoot = Get-ScadaReleaseRoot -FromDir $here }

$saved = Read-ScadaDbConfig -FromDir $here
if ($saved) {
    if (-not $PSBoundParameters.ContainsKey('SqlUser')) { $SqlUser = $saved.sqlUser }
    if (-not $PSBoundParameters.ContainsKey('SqlPass')) { $SqlPass = $saved.sqlPass }
    if (-not $PSBoundParameters.ContainsKey('SqlServer')) { $SqlServer = $saved.sqlServer }
    if (-not $PSBoundParameters.ContainsKey('SqlPort')) { $SqlPort = $saved.sqlPort }
    Write-Host "Loaded DB settings from scada-db.config.json" -ForegroundColor DarkGray
}

Write-Host "=== ChennaiSCADA full install ===" -ForegroundColor Cyan
Write-Host "Release root: $ReleaseRoot" -ForegroundColor DarkGray
Write-Host "Server IP:    $ServerIp" -ForegroundColor DarkGray
Write-Host "MySQL user:   $SqlUser" -ForegroundColor DarkGray

if (-not $SkipDatabase) {
    if ($UseExistingDatabase) {
        & (Join-Path $here "Import-VaMaster.ps1") -UseExisting -SqlUser $SqlUser -SqlPass $SqlPass
    }
    elseif ($VaMasterSqlFile) {
        $importArgs = @{
            SqlFile = $VaMasterSqlFile
            SqlUser = $SqlUser
            SqlPass = $SqlPass
            RecreateUser = $true
        }
        if ($FreshImport -and $ConfirmWipe) {
            $importArgs.FreshImport = $true
            $importArgs.ConfirmWipe = $true
        }
        & (Join-Path $here "Import-VaMaster.ps1") @importArgs
    }
    else {
        $state = Get-VaMasterState
        if ($state.Recommendation -eq 'use_existing') {
            Write-Host "Existing database detected ($($state.DeviceCount) devices). Using -UseExistingDatabase mode." -ForegroundColor Green
            & (Join-Path $here "Import-VaMaster.ps1") -UseExisting -SqlUser $SqlUser -SqlPass $SqlPass
        } else {
            throw "No database ready. Run .\Test-DatabaseState.ps1 then .\Configure-Database.ps1"
        }
    }
}

& (Join-Path $here "Test-ScadaPrereqs.ps1") -ServerIp $ServerIp -SqlUser $SqlUser -SqlPass $SqlPass
if ($LASTEXITCODE -ne 0) { throw "Pre-flight checks failed." }

$common = @{
    ReleaseRoot = $ReleaseRoot
    SqlServer   = $SqlServer
    SqlPort     = $SqlPort
    SqlUser     = $SqlUser
    SqlPass     = $SqlPass
    ServerIp    = $ServerIp
}
if ($Start) { $common.Start = $true }

& (Join-Path $here "Install-File_8888.ps1") @common

if ($Install8881) {
    & (Join-Path $here "Install-File_8881.ps1") @common
}

& (Join-Path $here "Install-File_5000.ps1") @common

Write-Host "`n=== INSTALL ALL COMPLETE ===" -ForegroundColor Green
Write-Host "TCP 8888:  Test-NetConnection -ComputerName $ServerIp -Port 8888" -ForegroundColor Cyan
if ($Install8881) {
    Write-Host "TCP 8881:  Test-NetConnection -ComputerName $ServerIp -Port 8881" -ForegroundColor Cyan
}
Write-Host "Dashboard: http://${ServerIp}:5000/index.php" -ForegroundColor Cyan
