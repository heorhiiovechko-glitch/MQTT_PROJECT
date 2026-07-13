param(
    [string]$ServerIp = "103.38.50.83",
    [int]$Port = 8888,
    [string]$Imei = "999888777666555"
)
$ErrorActionPreference = "Stop"

# Build 87 positional fields (indices 0..86); Type11 appends Date_S/Time_S via curdate()/curtime()
$f = New-Object string[] 87
for ($i = 0; $i -lt 87; $i++) { $f[$i] = "0" }
$f[0]  = "WTWMD"
$f[1]  = $Imei
$f[2]  = "10.07.2026"      # Date_F (dd.mm.yyyy -> code reorders to yyyy-mm-dd)
$f[3]  = "15:45:00"        # Time_F
$f[4]  = "WTS"             # Project_Version -> Type 11
$f[5]  = "S00001"          # ID_Number must contain 00001 (valid-telemetry branch)
$f[6]  = "1320.5"          # tag_grpm
$f[7]  = "22.4"            # tag_rrpm
$f[8]  = "5.2"             # tag_windspd (must be non-empty)
$f[9]  = "1.8"             # tag_pitch
$f[10] = "12.5"            # tag_react
$f[11] = "10-Jul-26"       # tag_date
$f[12] = "15:45:00"        # tag_time
$f[13] = "168.4"           # tag_power
$f[14] = "Run"             # tag_status
$f[52] = "400000"          # tag_gad_kwh (Gen1_Max source)
$f[58] = "100"             # tag_wtg_ok_hrs (parsed as double)

$csv = ($f -join ",")
$payload = '$' + $csv + '##'   # WTWMD + two '#' terminators

Write-Host "Sending Type11 WTS packet ($($f.Length) fields) for IMEI $Imei ..." -ForegroundColor Cyan
$client = New-Object System.Net.Sockets.TcpClient
$client.Connect($ServerIp, $Port)
$stream = $client.GetStream()
$bytes = [System.Text.Encoding]::ASCII.GetBytes($payload + "`r`n")
$stream.Write($bytes, 0, $bytes.Length)
$stream.Flush()
Start-Sleep -Milliseconds 1200
$client.Close()
Write-Host "Sent. Bytes=$($bytes.Length)" -ForegroundColor Green
