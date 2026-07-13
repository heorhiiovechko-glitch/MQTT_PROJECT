<#
.SYNOPSIS
  Queue a TCP command in MySQL, send a device packet, and verify the listener reply.

.PARAMETER Command
  start | stop | quick | reset | pause
#>
param(
    [string]$ServerIp = "103.38.50.83",
    [int]$Port = 8888,
    [string]$Imei = "862265073103570",
    [ValidateSet('start','stop','quick','reset','pause')]
    [string]$Command = 'start',
    [string]$MySqlUser = "chennai_scada_app",
    [string]$MySqlPassword = "ChennaiSCADA_App_2026"
)

$ErrorActionPreference = "Stop"

$commandMap = @{
    start = @{ state = '0'; payload = '$CFG<Start>' }
    stop  = @{ state = '1'; payload = '$CFG<Pause>' }
    quick = @{ state = '2'; payload = '$CFG<Quick>' }
    pause = @{ state = '3'; payload = '$CFG<Brake>' }
    reset = @{ state = '4'; payload = '$CFG<Reset>' }
}

function Invoke-MySqlQuery {
    param([string]$Sql)
    $prevErrorAction = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = cmd /c "mysql -u `"$MySqlUser`" -p`"$MySqlPassword`" -N -e `"$Sql`" 2>nul"
        if ($LASTEXITCODE -ne 0) {
            throw "mysql failed: $Sql"
        }
        return @($output | Where-Object { $_ -ne '' })
    } finally {
        $ErrorActionPreference = $prevErrorAction
    }
}

Write-Host "=== TCP command test: $Command for IMEI $Imei on ${ServerIp}:$Port ===" -ForegroundColor Cyan

$dbRow = Invoke-MySqlQuery "SELECT db_name FROM va_master.device_register WHERE IMEI = '$Imei' LIMIT 1;"
$customerDb = ($dbRow | Select-Object -First 1).ToString().Trim()
if (-not $customerDb) {
    throw "IMEI $Imei not found in va_master.device_register"
}

$state = $commandMap[$Command].state
$expectedPayload = $commandMap[$Command].payload
$now = Get-Date -Format 'yyyy-MM-dd HH:mm:ss'

Write-Host "Customer DB: $customerDb" -ForegroundColor DarkGray
Write-Host "Queue command state=$state expected payload=$expectedPayload" -ForegroundColor DarkGray

$countRow = Invoke-MySqlQuery "SELECT COUNT(*) FROM $customerDb.device_status WHERE IMEI = '$Imei';"
$count = [int]($countRow | Select-Object -First 1)
if ($count -eq 0) {
    Invoke-MySqlQuery "INSERT INTO $customerDb.device_status (IMEI, machine_state, machine_state_Z, Timestamp) VALUES ('$Imei', '$state', '$state', '$now');" | Out-Null
} else {
    Invoke-MySqlQuery "UPDATE $customerDb.device_status SET machine_state = '$state', machine_state_Z = '$state', Timestamp = '$now' WHERE IMEI = '$Imei';" | Out-Null
}

$packet = '$CMDTEST,' + $Imei + ',SMOKETEST##'
Write-Host "Sending packet: $packet" -ForegroundColor DarkGray

$client = New-Object System.Net.Sockets.TcpClient
$client.ReceiveTimeout = 5000
$client.SendTimeout = 5000
$client.Connect($ServerIp, $Port)
$stream = $client.GetStream()
$sendBytes = [System.Text.Encoding]::ASCII.GetBytes($packet + "`r`n")
$stream.Write($sendBytes, 0, $sendBytes.Length)
$stream.Flush()

Start-Sleep -Milliseconds 1500

$response = ''
$buffer = New-Object byte[] 256
try {
    if ($stream.DataAvailable) {
        $read = $stream.Read($buffer, 0, $buffer.Length)
        if ($read -gt 0) {
            $response = [System.Text.Encoding]::ASCII.GetString($buffer, 0, $read)
        }
    }
} catch {
    Write-Host "No TCP response read: $($_.Exception.Message)" -ForegroundColor Yellow
}

$client.Close()

Start-Sleep -Milliseconds 500

$statusLines = Invoke-MySqlQuery "SELECT machine_state, machine_state_Z, Timestamp FROM $customerDb.device_status WHERE IMEI = '$Imei' LIMIT 1;"
$statusLine = [string]($statusLines | Select-Object -First 1)
$parts = $statusLine -split "`t"
$machineState = if ($parts.Length -gt 0) { $parts[0] } else { '' }
$machineStateZ = if ($parts.Length -gt 1) { $parts[1] } else { '' }
$timestamp = if ($parts.Length -gt 2) { $parts[2] } else { '' }

Write-Host ""
Write-Host "=== RESULTS ===" -ForegroundColor Cyan
Write-Host ("TCP response     : {0}" -f ($(if ($response) { $response.Trim() } else { '(none received)' })))
Write-Host ("device_status    : machine_state=$machineState machine_state_Z=$machineStateZ ts=$timestamp")

$passResponse = ($response -like "*$expectedPayload*")
$passAck = ($machineStateZ -eq '-1')

if ($passResponse) {
    Write-Host "Payload check    : PASS ($expectedPayload)" -ForegroundColor Green
} else {
    Write-Host "Payload check    : FAIL (expected $expectedPayload)" -ForegroundColor Red
}

if ($passAck) {
    Write-Host "Ack check        : PASS (machine_state_Z=-1)" -ForegroundColor Green
} else {
    Write-Host "Ack check        : FAIL (machine_state_Z=$machineStateZ)" -ForegroundColor Red
}

if (-not $passResponse -or -not $passAck) {
    exit 1
}
