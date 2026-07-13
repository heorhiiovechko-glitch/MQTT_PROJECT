<#
.SYNOPSIS
  Report TCP listener health and per-device connection status (ONLINE / STALE / OFFLINE).

.DESCRIPTION
  Checks:
    - VersatileGPRSScada Windows services and TCP ports 8888 / 8881
    - va_master.device_register (registration)
    - Per-customer ip_table (last packet time, Valid_Pkt, IP)
    - Latest row in device_data_f{Format_Type} (telemetry insert path)

.PARAMETER ConfigFile
  Optional windops.config.json (MySQL credentials).

.PARAMETER OnlineMinutes
  Minutes since last packet to treat as ONLINE (default 5).

.PARAMETER StaleMinutes
  Minutes since last packet to treat as STALE; beyond this = OFFLINE (default 30).

.PARAMETER Imei
  Optional single IMEI filter.

.EXAMPLE
  powershell -File D:\MQTT\scripts\check-device-status.ps1

.EXAMPLE
  powershell -File D:\MQTT\scripts\check-device-status.ps1 -Imei 862265073103703
#>
[CmdletBinding()]
param(
    [string]$ConfigFile = "",
    [string]$ServerIp = "103.38.50.83",
    [int]$OnlineMinutes = 5,
    [int]$StaleMinutes = 30,
    [string]$Imei = ""
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

if (-not $ConfigFile) {
    $ConfigFile = Join-Path $ScriptDir "windops.config.json"
    if (-not (Test-Path $ConfigFile)) {
        $ConfigFile = Join-Path $ScriptDir "windops.config.json.example"
    }
}

. (Join-Path $ScriptDir "lib\windops-config.ps1")
$cfg = Resolve-WindOpsConfig -ConfigFile $(if (Test-Path $ConfigFile) { $ConfigFile } else { $null })

$mysqlHost = $cfg.mysql.host
$mysqlPort = $cfg.mysql.port
$mysqlUser = $cfg.mysql.user
$mysqlPass = if ($cfg.mysql.password) { $cfg.mysql.password } else { "ChennaiSCADA_App_2026" }
$masterDb = $cfg.mysql.database

function Find-MySqlExe {
    $cmd = Get-Command mysql -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @(
        "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe",
        "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe"
    )
    foreach ($p in $candidates) {
        if (Test-Path $p) { return $p }
    }
    throw "mysql.exe not found on PATH or in Program Files\MySQL"
}

function Invoke-MySqlQuery {
    param([Parameter(Mandatory)][string]$Sql)
    $mysql = Find-MySqlExe
    $prev = $env:MYSQL_PWD
    $env:MYSQL_PWD = $mysqlPass
    try {
        $out = & $mysql -N -B -h $mysqlHost -P $mysqlPort -u $mysqlUser -e $Sql 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw ($out | Out-String)
        }
        return $out
    }
    finally {
        if ($null -eq $prev) { Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue }
        else { $env:MYSQL_PWD = $prev }
    }
}

function Get-ConnectionLabel {
    param(
        $LastPacket,
        [int]$ValidPkt,
        [int]$ErrorPkt,
        [int]$RegStatus
    )
    if ($RegStatus -ne 1) { return "DISABLED" }
    if (-not $LastPacket -or $LastPacket -eq "NULL") { return "NEVER SEEN" }
    if ($ValidPkt -ne 1 -or $ErrorPkt -ne 0) { return "PACKET ERROR" }
    try { $dt = [datetime]$LastPacket } catch { return "NEVER SEEN" }
    $mins = ([datetime]::Now - $dt).TotalMinutes
    if ($mins -le $OnlineMinutes) { return "ONLINE" }
    if ($mins -le $StaleMinutes) { return "STALE" }
    return "OFFLINE"
}

function Get-DataLabel {
    param($LastTelemetry, $ConnectionLabel)
    if ($ConnectionLabel -in @("DISABLED", "NEVER SEEN")) { return "N/A" }
    if (-not $LastTelemetry -or $LastTelemetry -eq "NULL") { return "NO ROWS" }
    try { $dt = [datetime]$LastTelemetry } catch { return "NO ROWS" }
    $mins = ([datetime]::Now - $dt).TotalMinutes
    if ($mins -le $OnlineMinutes) { return "OK" }
    if ($mins -le $StaleMinutes) { return "STALE" }
    return "OLD"
}

function Test-TcpPort {
    param([string]$Ip, [int]$Port)
    try {
        $c = New-Object System.Net.Sockets.TcpClient
        $iar = $c.BeginConnect($Ip, $Port, $null, $null)
        $ok = $iar.AsyncWaitHandle.WaitOne(2000, $false)
        if ($ok -and $c.Connected) { $c.Close(); return $true }
        $c.Close()
        return $false
    }
    catch { return $false }
}

function Write-StatusLine {
    param([string]$Label, [string]$Value, [string]$Good = "", [string]$Bad = "")
    $color = "White"
    if ($Good -and $Value -match $Good) { $color = "Green" }
    elseif ($Bad -and $Value -match $Bad) { $color = "Red" }
    elseif ($Value -match 'STALE|PACKET') { $color = "Yellow" }
    Write-Host ("  {0,-22} {1}" -f ($Label + ":"), $Value) -ForegroundColor $color
}

Write-Host ""
Write-Host "=== SCADA device connection status ===" -ForegroundColor Cyan
Write-Host ("  {0:yyyy-MM-dd HH:mm:ss}" -f (Get-Date))
Write-Host ("  ONLINE <= {0} min | STALE <= {1} min | else OFFLINE" -f $OnlineMinutes, $StaleMinutes)
Write-Host ""

Write-Host "--- TCP listeners ---" -ForegroundColor Cyan
$svcMap = @{
    "VersatileGPRSScadaTest" = 8888
    "VersatileGPRSScada8881" = 8881
}
foreach ($name in $svcMap.Keys) {
    $port = $svcMap[$name]
    $svc = Get-Service -Name $name -ErrorAction SilentlyContinue
    $svcState = if ($svc) { $svc.Status.ToString() } else { "NOT INSTALLED" }
    $portUp = Test-TcpPort -Ip $ServerIp -Port $port
    Write-StatusLine "Service $name" "$svcState" "Running" "Stopped|NOT"
    Write-StatusLine "Port $port ($ServerIp)" $(if ($portUp) { "REACHABLE" } else { "DOWN" }) "REACHABLE" "DOWN"
}
$wd = Get-Service -Name "VersatileWD" -ErrorAction SilentlyContinue
Write-StatusLine "Service VersatileWD" $(if ($wd) { $wd.Status.ToString() } else { "NOT INSTALLED" }) "Running" "Stopped|NOT"
Write-Host ""

$deviceSql = @"
SELECT IMEI, Device_Name, db_name, Format_Type, Status
FROM $masterDb.device_register
"@
if ($Imei) {
    $deviceSql += " WHERE IMEI = '$Imei'"
}
$deviceSql += " ORDER BY db_name, IMEI;"

$deviceRows = @(Invoke-MySqlQuery -Sql $deviceSql)
if (-not $deviceRows -or $deviceRows.Count -eq 0) {
    Write-Host "No devices found in device_register." -ForegroundColor Yellow
    exit 0
}

$results = New-Object System.Collections.Generic.List[object]

foreach ($row in $deviceRows) {
    $parts = $row -split "`t"
    if ($parts.Count -lt 5) { continue }

    $imeiVal = $parts[0]
    $devName = $parts[1]
    $dbName = $parts[2]
    $formatType = [int]$parts[3]
    $regStatus = [int]$parts[4]
    $dataTable = "device_data_f$formatType"

    $ipSql = @"
SELECT IFNULL(IP_Address,''), IFNULL(Date_Stamp_Data,''), IFNULL(Valid_Pkt,0), IFNULL(Error_Pkt,0)
FROM $dbName.ip_table WHERE IMEI = '$imeiVal' LIMIT 1;
"@
    $ipRow = $null
    try { $ipRow = Invoke-MySqlQuery -Sql $ipSql } catch { $ipRow = $null }

    $ipAddr = ""
    $lastPacket = $null
    $validPkt = 0
    $errorPkt = 0
    if ($ipRow) {
        $ipParts = ($ipRow | Select-Object -First 1) -split "`t"
        if ($ipParts.Count -ge 4) {
            $ipAddr = $ipParts[0]
            $lastPacket = $ipParts[1]
            $validPkt = [int]$ipParts[2]
            $errorPkt = [int]$ipParts[3]
        }
    }

    $lastTelemetry = $null
    $lastStatus = ""
    $tableExistsSql = "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$dbName' AND table_name='$dataTable';"
    $tableExists = [int](Invoke-MySqlQuery -Sql $tableExistsSql)
    if ($tableExists -gt 0) {
        $dataSql = @"
SELECT IFNULL(Status,''), IFNULL(CONCAT(Date_S,' ',Time_S),'')
FROM $dbName.$dataTable
WHERE IMEI = '$imeiVal'
ORDER BY Record_Index DESC
LIMIT 1;
"@
        try {
            $dataRow = Invoke-MySqlQuery -Sql $dataSql
            if ($dataRow) {
                $dParts = ($dataRow | Select-Object -First 1) -split "`t"
                if ($dParts.Count -ge 2) {
                    $lastStatus = $dParts[0]
                    $lastTelemetry = $dParts[1]
                }
            }
        }
        catch {
            $altSql = @"
SELECT IFNULL(status,''), IFNULL(CONCAT(date_s,' ',time_s),'')
FROM $dbName.$dataTable
WHERE IMEI = '$imeiVal'
ORDER BY Record_Index DESC
LIMIT 1;
"@
            try {
                $dataRow = Invoke-MySqlQuery -Sql $altSql
                if ($dataRow) {
                    $dParts = ($dataRow | Select-Object -First 1) -split "`t"
                    if ($dParts.Count -ge 2) {
                        $lastStatus = $dParts[0]
                        $lastTelemetry = $dParts[1]
                    }
                }
            }
            catch { }
        }
    }

    $conn = Get-ConnectionLabel -LastPacket $lastPacket -ValidPkt $validPkt -ErrorPkt $errorPkt -RegStatus $regStatus
    $data = Get-DataLabel -LastTelemetry $lastTelemetry -ConnectionLabel $conn

    $minsAgo = ""
    if ($lastPacket -and $lastPacket -ne "NULL") {
        try {
            $minsAgo = [math]::Round((([datetime]::Now - [datetime]$lastPacket).TotalMinutes), 1)
        }
        catch { $minsAgo = "" }
    }

    $results.Add([pscustomobject]@{
        IMEI           = $imeiVal
        Device         = $devName
        Database       = $dbName
        Format         = $formatType
        Connection     = $conn
        DataInsert     = $data
        LastPacket     = if ($lastPacket -and $lastPacket -ne "NULL") { $lastPacket } else { "-" }
        MinsAgo        = if ($minsAgo -ne "") { $minsAgo } else { "-" }
        IP             = if ($ipAddr) { $ipAddr } else { "-" }
        LastStatus     = if ($lastStatus) { $lastStatus } else { "-" }
        LastTelemetry  = if ($lastTelemetry -and $lastTelemetry -ne "NULL") { $lastTelemetry.Trim() } else { "-" }
        ValidPkt       = $validPkt
        ErrorPkt       = $errorPkt
    })
}

Write-Host "--- Devices ---" -ForegroundColor Cyan
$results | Format-Table -AutoSize IMEI, Device, Connection, DataInsert, MinsAgo, LastPacket, IP, LastStatus, Format, Database

$summary = $results | Group-Object Connection | Sort-Object Name
Write-Host "--- Summary ---" -ForegroundColor Cyan
foreach ($g in $summary) {
    Write-Host ("  {0,-14} {1}" -f $g.Name, $g.Count)
}
Write-Host ""
