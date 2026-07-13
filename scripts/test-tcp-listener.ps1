<#
.SYNOPSIS
  Stage-1 functional smoke test for the legacy Versatile/ChennaiSCADA TCP listener.

  Sends packets to the running listener and verifies:
    - Port accepts a TCP connection (1E.1 Port up)
    - A well-formed (but UNREGISTERED-IMEI) packet is parsed and logged (1E.2/1E.3 ingest path, safe: no customer-DB writes)
    - A malformed packet does not crash the listener (1E.5 error handling)

  Uses an unregistered IMEI so nothing is written to production customer DBs
  (registered IMEIs live in device_register; unknown IMEIs only hit a SELECT + a log-file write).

.PARAMETER ServerIp
  IP the listener is bound to (default 103.38.50.83).

.PARAMETER Port
  TCP port (8888 or 8881).

.PARAMETER Imei
  Unregistered test IMEI (must NOT exist in va_master.device_register).
#>
param(
    [string]$ServerIp = "103.38.50.83",
    [int]$Port = 8888,
    [string]$Imei = "111111111111111"
)

$ErrorActionPreference = "Stop"
$results = [ordered]@{}

function Send-Packet {
    param([string]$Payload)
    $client = New-Object System.Net.Sockets.TcpClient
    $client.Connect($ServerIp, $Port)
    $stream = $client.GetStream()
    $bytes = [System.Text.Encoding]::ASCII.GetBytes($Payload + "`r`n")
    $stream.Write($bytes, 0, $bytes.Length)
    $stream.Flush()
    Start-Sleep -Milliseconds 800
    $client.Close()
}

Write-Host "=== Stage-1 TCP listener test : $ServerIp`:$Port (IMEI=$Imei) ===" -ForegroundColor Cyan

# 1E.1 Port up
try {
    $c = New-Object System.Net.Sockets.TcpClient
    $c.Connect($ServerIp, $Port)
    $results["1E.1 Port up"] = if ($c.Connected) { "PASS" } else { "FAIL" }
    $c.Close()
} catch {
    $results["1E.1 Port up"] = "FAIL: $($_.Exception.Message)"
}

# 1E.2 Well-formed packet (unregistered IMEI -> parse + UNKNOWN log, no customer-DB write)
try {
    Send-Packet -Payload ('$TEST,{0},SMOKETEST#' -f $Imei)
    $results["1E.2 Well-formed packet accepted"] = "SENT"
} catch {
    $results["1E.2 Well-formed packet accepted"] = "FAIL: $($_.Exception.Message)"
}

# 1E.5 Malformed packet should not crash the listener
try {
    Send-Packet -Payload 'GARBAGE_NO_DELIMS_1234567890'
    $results["1E.5 Malformed packet sent"] = "SENT"
} catch {
    $results["1E.5 Malformed packet sent"] = "FAIL: $($_.Exception.Message)"
}

Start-Sleep -Seconds 2

# Verify listener still alive + still listening
$svc = Get-Service -Name VersatileGPRSScadaTest -ErrorAction SilentlyContinue
$results["Listener service still Running"] = if ($svc -and $svc.Status -eq 'Running') { "PASS" } else { "FAIL ($($svc.Status))" }

$listening = Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue
$results["Port $Port still listening"] = if ($listening) { "PASS" } else { "FAIL" }

# Look for the per-IMEI UNKNOWN log written by ActionLog (path has a space: 'wwwroot ')
$today = (Get-Date).ToString("dd_MM_yyyy")
$logRoots = @(
    "C:\inetpub\wwwroot \versatile_log\EventLog\$today",
    "C:\inetpub\wwwroot\versatile_log\EventLog\$today"
)
$logHit = $null
foreach ($r in $logRoots) {
    if (Test-Path $r) {
        $f = Get-ChildItem $r -Recurse -Filter "*$Imei*" -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($f) { $logHit = $f.FullName; break }
    }
}
$results["1E.2/1E.3 Per-IMEI log written"] = if ($logHit) { "PASS ($logHit)" } else { "NOT FOUND (checked $($logRoots -join '; '))" }

Write-Host ""
Write-Host "=== RESULTS ===" -ForegroundColor Cyan
foreach ($k in $results.Keys) {
    $v = $results[$k]
    $color = if ($v -like "PASS*" -or $v -eq "SENT") { "Green" } elseif ($v -like "FAIL*") { "Red" } else { "Yellow" }
    Write-Host ("{0,-40} {1}" -f $k, $v) -ForegroundColor $color
}
